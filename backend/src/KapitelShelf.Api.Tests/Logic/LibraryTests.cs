// <copyright file="LibraryTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.BookParser;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.CloudStorages;
using KapitelShelf.Api.Logic.Exceptions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.CloudStorages;
using KapitelShelf.Api.Logic.Interfaces.MetadataScraper;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Api.Settings;
using KapitelShelf.Api.Utils;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.CloudStorage;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Models.Watchlists;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Quartz;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Tests the libraries of profiles with a real PostgreSQL database.
/// </summary>
[TestFixture]
public class LibraryTests
{
    private PostgreSqlContainer postgres;
    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private IDbContextFactory<KapitelShelfDBContext> dbContextFactory;
    private Mapper mapper;
    private IBookParserManager bookParserManager;
    private IBookStorage bookStorage;
    private IAmazonScraper amazonScraper;
    private INotificationsLogic notifications;
    private string cloudDirectory;

    private BooksLogic books;
    private SeriesLogic series;
    private WatchlistLogic watchlist;
    private CloudStoragesLogic storages;

    private Guid jane;
    private Guid tom;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16.8").Build();
        await this.postgres.StartAsync();

        this.dbOptions = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;

        using var context = this.CreateContext();
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Teardown database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup() => await this.postgres.DisposeAsync();

    /// <summary>
    /// Sets up the logic classes and two profiles before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        this.cloudDirectory = Directory.CreateTempSubdirectory().FullName;

        this.dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        this.dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(this.CreateContext()));

        this.mapper = Testhelper.CreateMapper();
        this.notifications = Substitute.For<INotificationsLogic>();

        this.bookParserManager = Substitute.For<IBookParserManager>();
        this.bookParserManager.SupportedFileEndings().Returns(["epub"]);
        this.bookParserManager.Parse(Arg.Any<IFormFile>())
            .Returns(x => new BookParsingResult { Book = CreateBookDto(Path.GetFileNameWithoutExtension(x.Arg<IFormFile>().FileName)) });

        this.bookStorage = Substitute.For<IBookStorage>();
        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(x => new FileInfoDTO
        {
            FilePath = $"{x.Arg<Guid>()}/{x.Arg<IFormFile>().FileName}",
            FileSizeBytes = 1,
            MimeType = "application/epub+zip",
            Sha256 = x.Arg<IFormFile>().Checksum(),
        });

        this.amazonScraper = Substitute.For<IAmazonScraper>();
        var metadataScraperManager = Substitute.For<IMetadataScraperManager>();
        metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(this.amazonScraper);

        this.books = new BooksLogic(
            this.dbContextFactory,
            this.mapper,
            this.bookParserManager,
            this.bookStorage,
            metadataScraperManager,
            this.notifications,
            Substitute.For<IAiManager>(),
            Substitute.For<ICategoriesLogic>(),
            Substitute.For<ITagsLogic>());
        this.series = new SeriesLogic(this.dbContextFactory, this.mapper, this.books);
        this.watchlist = new WatchlistLogic(
            this.dbContextFactory,
            this.mapper,
            this.series,
            this.books,
            this.bookStorage,
            Substitute.For<IMetadataLogic>(),
            Substitute.For<IWatchlistScraperManager>(),
            this.notifications,
            Substitute.For<ILogger<WatchlistLogic>>());

        var cloudStorage = Substitute.For<ICloudStorage>();
        cloudStorage.FullPath(Arg.Any<CloudStorageDTO>(), StaticConstants.CloudStorageCloudDataSubPath).Returns(this.cloudDirectory);
        this.storages = new CloudStoragesLogic(
            this.dbContextFactory,
            this.mapper,
            new KapitelShelfSettings(),
            Substitute.For<ISchedulerFactory>(),
            Substitute.For<IProcessUtils>(),
            cloudStorage,
            Substitute.For<ILogger<CloudStoragesLogic>>(),
            this.bookParserManager,
            this.books,
            Substitute.For<IDynamicSettingsManager>(),
            this.notifications);

        this.jane = await this.AddProfile("Jane");
        this.tom = await this.AddProfile("Tom");
    }

    /// <summary>
    /// Deletes the cloud directory after each test.
    /// </summary>
    [TearDown]
    public void TearDown() => Directory.Delete(this.cloudDirectory, true);

    /// <summary>
    /// Tests that a manually created book is only added to the library of its profile.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBook_AddsToLibrary()
    {
        var book = await this.CreateBook("Book".Unique(), this.jane);

        Assert.That(await this.LibrariesOf(book), Is.EqualTo(new[] { this.jane }));
    }

    /// <summary>
    /// Tests that creating an existing book returns the existing one, without adding it to the library.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBook_ReturnsExistingBooks_WhenDuplicate()
    {
        var title = "Book".Unique();
        var book = await this.CreateBook(title, this.jane);

        var exception = await Assert.ThrowsAsync<DuplicateBookException>(() => this.CreateBook(title, this.tom));

        Assert.Multiple(async () =>
        {
            Assert.That(exception!.ExistingBooks.Select(x => x.Id), Is.EqualTo(new[] { book }));
            Assert.That(await this.LibrariesOf(book), Is.EqualTo(new[] { this.jane }));
        });
    }

    /// <summary>
    /// Tests that an imported file is added to the library, and that a second profile gets the same book.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBook_AddsExistingBook_ForSecondProfile()
    {
        var title = "Book".Unique();

        var first = await this.books.ImportBookAsync(CreateFile(title, title), this.jane);
        var second = await this.books.ImportBookAsync(CreateFile(title, $"{title} other"), this.tom);

        var id = first.ImportedBooks.Single().Id;
        var book = await this.books.GetBookByIdAsync(id);
        Assert.Multiple(async () =>
        {
            Assert.That(first.ImportedBooks.Single().AlreadyExisted, Is.False);
            Assert.That(second.Errors, Is.Empty);
            Assert.That(second.ImportedBooks.Single().Id, Is.EqualTo(id));
            Assert.That(second.ImportedBooks.Single().Title, Is.EqualTo(title));
            Assert.That(second.ImportedBooks.Single().AlreadyExisted, Is.True);
            Assert.That(book!.Location!.FileInfo!.Sha256, Is.EqualTo(CreateFile(title, title).Checksum()));
            Assert.That(book.Libraries.Select(x => x.Id), Is.EquivalentTo([this.jane, this.tom]));
            Assert.That(await this.LibrariesOf(id), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// Tests that the same file adds the existing book, even if it was renamed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBook_AddsExistingBook_WithSameFile()
    {
        var content = "content".Unique();
        var first = await this.books.ImportBookAsync(CreateFile("Old".Unique(), content), this.jane);
        var second = await this.books.ImportBookAsync(CreateFile("New".Unique(), content), this.tom);

        Assert.That(second.ImportedBooks.Single().Id, Is.EqualTo(first.ImportedBooks.Single().Id));
    }

    /// <summary>
    /// Tests that a file is attached to an existing book without a file.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBook_AttachesMissingFile()
    {
        var title = "Book".Unique();
        var id = await this.CreateBook(title, this.jane);

        var result = await this.books.ImportBookAsync(CreateFile(title, title), this.tom);

        var book = await this.books.GetBookByIdAsync(id);
        Assert.Multiple(() =>
        {
            Assert.That(result.ImportedBooks.Single().Id, Is.EqualTo(id));
            Assert.That(book!.Location!.FileInfo, Is.Not.Null);
            Assert.That(book.Libraries, Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// Tests that a book with a different author is rejected, and that the same author is preferred if several books match.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBook_ChecksAuthor()
    {
        var title = "Book".Unique();
        var doe = await this.CreateBook(title, this.jane, "Doe");

        this.SetupParse(title, "Roe");
        var different = await this.books.ImportBookAsync(CreateFile(title, title), this.tom);
        var librariesAfterDifferent = await this.LibrariesOf(doe);

        var roe = (await this.books.CreateBookAsync(CreateDto(title, "Roe"), allowDuplicate: true))!.Id;
        var matching = await this.books.ImportBookAsync(CreateFile(title, title), this.tom);

        Assert.Multiple(() =>
        {
            Assert.That(different.Errors.Single(), Does.Contain(title).And.Contain("Doe").And.Contain("Roe"));
            Assert.That(different.ImportedBooks, Is.Empty);
            Assert.That(librariesAfterDifferent, Is.EqualTo(new[] { this.jane }));
            Assert.That(matching.ImportedBooks.Single().Id, Is.EqualTo(roe));
        });
    }

    /// <summary>
    /// Tests that a bulk import adds new and existing books and tells the user which ones existed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBulk_AddsNewAndExistingBooks()
    {
        var (existingTitle, newTitle) = ("Existing".Unique(), "New".Unique());
        var existing = await this.CreateBook(existingTitle, this.jane);
        this.bookParserManager.IsBulkFile(Arg.Any<IFormFile>()).Returns(true);
        this.bookParserManager.ParseBulk(Arg.Any<IFormFile>()).Returns(
        [
            new BookParsingResult { Book = CreateBookDto(existingTitle) },
            new BookParsingResult { Book = CreateBookDto(newTitle) },
        ]);

        var result = await this.books.ImportBookAsync(CreateFile("books", "csv"), this.tom);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.ImportedBooks.Select(x => (x.Title, x.AlreadyExisted)), Is.EqualTo([(existingTitle, true), (newTitle, false)]));
            Assert.That(await this.LibrariesOf(existing), Has.Count.EqualTo(2));
            Assert.That(await this.LibrariesOf(result.ImportedBooks[1].Id), Is.EqualTo(new[] { this.tom }));
        });
        _ = this.notifications.ReceivedWithAnyArgs(1).AddNotification("BookBulkImportExisting");
    }

    /// <summary>
    /// Tests that an amazon import adds new books, and existing ones by their asin or title.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportFromAsin_AddsNewAndExistingBooks()
    {
        var (asin, title) = ("ASIN".Unique(), "Book".Unique());
        this.amazonScraper.ScrapeFromAsin(Arg.Any<string>()).Returns(new MetadataDTO { Title = title });

        var first = await this.books.ImportBookFromAsinAsync(asin, this.jane);
        var sameAsin = await this.books.ImportBookFromAsinAsync(asin, this.tom);
        var other = await this.AddProfile("Other");
        var sameTitle = await this.books.ImportBookFromAsinAsync("ASIN".Unique(), other);

        var id = first!.ImportedBooks.Single().Id;
        Assert.Multiple(async () =>
        {
            Assert.That(first.ImportedBooks.Single().AlreadyExisted, Is.False);
            Assert.That(sameAsin!.ImportedBooks.Single().AlreadyExisted, Is.True);
            Assert.That(sameTitle!.ImportedBooks.Single().Id, Is.EqualTo(id));
            Assert.That(await this.LibrariesOf(id), Is.EquivalentTo([this.jane, this.tom, other]));
        });
    }

    /// <summary>
    /// Tests that watchlist results are added to the library, also if the book already exists.
    /// </summary>
    /// <param name="exists">Whether the book already exists.</param>
    /// <returns>A task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task AddWatchlistResult_AddsToLibrary(bool exists)
    {
        var title = "Volume".Unique();
        var existing = exists ? await this.CreateBook(title, this.jane) : Guid.Empty;
        var result = new WatchlistResultModel
        {
            Id = Guid.NewGuid(),
            Series = new SeriesModel { Name = "Series".Unique() },
            Volume = 2,
            Title = title,
            LocationUrl = "ASIN".Unique(),
            LocationType = LocationType.Kindle,
        };
        using (var context = this.CreateContext())
        {
            context.WatchlistResults.Add(result);
            await context.SaveChangesAsync();
        }

        var (book, alreadyExisted) = await this.watchlist.AddResultToLibrary(result.Id, this.tom);

        Assert.Multiple(async () =>
        {
            Assert.That(alreadyExisted, Is.EqualTo(exists));
            Assert.That(await this.LibrariesOf(book!.Id), Is.EquivalentTo(exists ? [this.jane, this.tom] : new[] { this.tom }));
            if (exists)
            {
                Assert.That(book.Id, Is.EqualTo(existing));
            }
        });
    }

    /// <summary>
    /// Tests that a library contains whole series, also with books that others added.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Views_FilterSeries()
    {
        var name = "Series".Unique();
        await this.CreateBook("One".Unique(), this.jane, series: name, number: 1);
        await this.CreateBook("Other".Unique(), this.tom);

        // e.g. imported by a cloud storage without profiles
        var term = "Two".Unique();
        var two = CreateDto(term);
        two.Series = new CreateSeriesDTO { Name = name };
        two.SeriesNumber = 2;
        await this.books.CreateBookAsync(two);

        var janes = await this.GetSeries(this.jane);
        var tomsBefore = await this.GetSeries(this.tom);
        await this.series.AddToLibraryAsync(janes.Items.Single().Id, this.tom);
        var toms = await this.GetSeries(this.tom, pageSize: 1);

        Assert.Multiple(async () =>
        {
            Assert.That(janes.TotalCount, Is.EqualTo(1));
            Assert.That(janes.Items.Single().TotalBooks, Is.EqualTo(2));
            Assert.That(janes.Items.Single().LastVolume!.SeriesNumber, Is.EqualTo(2));
            Assert.That(tomsBefore.TotalCount, Is.EqualTo(1));
            Assert.That(toms.Items, Has.Count.EqualTo(1));
            Assert.That(toms.TotalCount, Is.EqualTo(2));
            Assert.That((await this.books.Search(term, 1, 10, this.tom)).TotalCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Tests that merged series and moved books stay in the libraries, and that a scan doesn't add them again.
    /// </summary>
    /// <param name="merge">Whether to merge the series or to move the book.</param>
    /// <returns>A task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task MovedBooks_StayInLibraries(bool merge)
    {
        var storage = await this.AddStorage(this.jane, this.tom);
        var title = "Cloud".Unique();
        await this.WriteCloudFile(title);
        await this.storages.ScanStorageForBooks(storage);
        var book = await this.BookId(title);
        await this.series.RemoveFromLibraryAsync(await this.SeriesId(book), this.tom);

        var target = "Target".Unique();
        var targetBook = await this.CreateBook("Book".Unique(), await this.AddProfile("Other"), series: target);
        if (merge)
        {
            await this.series.MergeSeries(await this.SeriesId(targetBook), [await this.SeriesId(book)]);
        }
        else
        {
            var dto = await this.books.GetBookByIdAsync(book);
            dto!.Series = new SeriesDTO { Name = target };
            await this.books.UpdateBookAsync(book, dto);
        }

        await this.storages.ScanStorageForBooks(storage);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.SeriesId(book), Is.EqualTo(await this.SeriesId(targetBook)));
            Assert.That(await this.LibrariesOf(book), Does.Contain(this.jane).And.Not.Contain(this.tom));
            Assert.That(await this.LibrariesOf(book), Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// Tests that the lists to manage items only contain, count and sort by the books in the selected view.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ManageLists_FilterByView()
    {
        var first = "First".Unique();
        var shared = "Shared".Unique();
        await this.CreateBookWithMetadata(first, first, this.jane);
        await this.CreateBookWithMetadata(first, first, this.jane);
        await this.CreateBookWithMetadata(shared, shared, this.jane);
        await this.CreateBookWithMetadata(shared, "Other".Unique(), this.tom);
        await this.CreateBookWithMetadata(shared, "Other".Unique(), this.tom);
        await this.CreateBookWithMetadata("Other".Unique(), "Other".Unique(), this.tom);

        var authorsLogic = new AuthorsLogic(this.dbContextFactory, this.mapper);
        var categoriesLogic = new CategoriesLogic(this.dbContextFactory, this.mapper);
        var tagsLogic = new TagsLogic(this.dbContextFactory, this.mapper);

        var janesBooks = await this.books.GetBooksAsync(1, 2, BookSortByDTO.Default, SortDirectionDTO.Desc, null, this.jane);
        var authors = await authorsLogic.GetAuthorsAsync(1, 10, AuthorSortByDTO.TotalBooks, SortDirectionDTO.Desc, null, this.jane);
        var categories = await categoriesLogic.GetCategoriesAsync(1, 10, CategorySortByDTO.TotalBooks, SortDirectionDTO.Desc, null, this.jane);
        var tags = await tagsLogic.GetTagsAsync(1, 10, TagSortByDTO.TotalBooks, SortDirectionDTO.Desc, null, this.jane);
        var seriesList = await this.series.GetSeriesAsync(1, 10, SeriesSortByDTO.TotalBooks, SortDirectionDTO.Desc, null, this.jane);
        var allTags = await tagsLogic.GetTagsAsync(1, 1000, TagSortByDTO.TotalBooks, SortDirectionDTO.Desc, null);

        // "shared" has more books overall, but fewer in the library of jane
        var expected = new[] { (first, 2), (shared, 1) };
        Assert.Multiple(() =>
        {
            Assert.That(janesBooks.Items, Has.Count.EqualTo(2));
            Assert.That(janesBooks.TotalCount, Is.EqualTo(3));
            Assert.That(authors.Items.Select(x => (x.LastName, x.TotalBooks ?? 0)), Is.EqualTo(expected));
            Assert.That(categories.Items.Select(x => (x.Name, x.TotalBooks ?? 0)), Is.EqualTo(expected));
            Assert.That(tags.Items.Select(x => (x.Name, x.TotalBooks ?? 0)), Is.EqualTo(expected));
            Assert.That(seriesList.Items.Select(x => (x.Name, x.TotalBooks ?? 0)), Is.EqualTo(expected));
            Assert.That(tags.TotalCount, Is.EqualTo(2));
            Assert.That(allTags.Items.Single(x => x.Name == shared).TotalBooks, Is.EqualTo(3));
        });
    }

    /// <summary>
    /// Tests that the search only returns and counts books in the selected view.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Search_FiltersByView()
    {
        var term = "Searchterm".Unique();
        await this.CreateBook($"{term} 1", this.jane);
        await this.CreateBook($"{term} 2", this.jane);
        await this.CreateBook($"{term} 3", this.tom);

        var janes = await this.books.Search(term, 1, 1, this.jane);
        var all = await this.books.Search(term, 1, 10);

        Assert.Multiple(() =>
        {
            Assert.That(janes.Items, Has.Count.EqualTo(1));
            Assert.That(janes.TotalCount, Is.EqualTo(2));
            Assert.That(all.TotalCount, Is.EqualTo(3));
        });
    }

    /// <summary>
    /// Tests that removing a series only affects the library of one profile.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RemoveFromLibrary_KeepsEverythingElse()
    {
        var book = await this.CreateBook("Book".Unique(), this.jane);
        var seriesId = await this.SeriesId(book);
        await this.series.AddToLibraryAsync(seriesId, this.tom);
        await this.books.MarkBookAsReading(book, this.jane, null);
        using (var context = this.CreateContext())
        {
            context.UserBookMetadata.Add(new UserBookMetadataModel { BookId = book, UserId = this.jane, Rating = 8 });
            await context.SaveChangesAsync();
        }

        await this.series.RemoveFromLibraryAsync(seriesId, this.jane);
        await this.books.CleanupDatabase();

        var kept = await this.books.GetBookByIdAsync(book);
        using var assertContext = this.CreateContext();
        Assert.Multiple(async () =>
        {
            Assert.That(kept!.Rating, Is.EqualTo(8));
            Assert.That(kept.Libraries.Select(x => x.Id), Is.EqualTo(new[] { this.tom }));
            Assert.That((await this.series.GetSeriesByIdAsync(seriesId))!.Libraries.Select(x => x.Id), Is.EqualTo(new[] { this.tom }));
            Assert.That(await assertContext.ReadingBooks.AnyAsync(x => x.BookId == book && x.UserId == this.jane), Is.True);
        });
        this.bookStorage.DidNotReceive().DeleteDirectory(book);
    }

    /// <summary>
    /// Tests adding a series twice and adding unknown series or profiles.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddToLibrary_HandlesRepeatedAndUnknown()
    {
        var book = await this.CreateBook("Book".Unique(), this.jane);
        var seriesId = await this.SeriesId(book);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.series.AddToLibraryAsync(seriesId, this.jane), Is.True);
            Assert.That(await this.series.AddToLibraryAsync(seriesId, Guid.NewGuid()), Is.False);
            Assert.That(await this.series.AddToLibraryAsync(Guid.NewGuid(), this.jane), Is.False);
            Assert.That(await this.books.AddToLibraryAsync(Guid.NewGuid(), this.jane), Is.False);
            Assert.That(await this.LibrariesOf(book), Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// Tests that deleting a book deletes it for everyone.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteBook_RemovesItFromAllLibraries()
    {
        var book = await this.CreateBook("Book".Unique(), this.jane);
        await this.books.AddToLibraryAsync(book, this.tom);

        await this.books.DeleteBookAsync(book);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.LibrariesOf(book), Is.Empty);
            Assert.That(await this.books.GetBookByIdAsync(book), Is.Null);
        });
    }

    /// <summary>
    /// Tests that the books of a deleted profile are kept.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteProfile_KeepsBooks()
    {
        var title = "Book".Unique();
        var book = await this.CreateBook(title, this.jane);
        await this.AddStorage(this.jane);

        await new UsersLogic(this.dbContextFactory, this.mapper).DeleteUserAsync(this.jane);
        await this.books.CleanupDatabase();

        Assert.Multiple(async () =>
        {
            Assert.That(await this.LibrariesOf(book), Is.Empty);
            Assert.That((await this.books.Search(title, 1, 10)).Items.Select(x => x.Id), Does.Contain(book));
        });
    }

    /// <summary>
    /// Tests that scans add series to all profiles of the storage, but don't add removed series again, also not with new volumes.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ScanStorage_AddsSeriesOnlyOnce()
    {
        var storage = await this.AddStorage(this.jane, this.tom);
        var title = "Cloud".Unique();
        await this.WriteCloudFile(title);

        await this.storages.ScanStorageForBooks(storage);
        var book = await this.BookId(title);
        var afterFirstScan = await this.LibrariesOf(book);

        await this.series.RemoveFromLibraryAsync(await this.SeriesId(book), this.tom);
        var newVolume = "Volume".Unique();
        await this.WriteCloudFile(newVolume);
        var parsed = CreateBookDto(newVolume);
        parsed.Series = new SeriesDTO { Name = title };
        this.bookParserManager.Parse(Arg.Any<IFormFile>()).Returns(new BookParsingResult { Book = parsed });
        await this.storages.ScanStorageForBooks(storage);

        Assert.Multiple(async () =>
        {
            Assert.That(afterFirstScan, Is.EquivalentTo([this.jane, this.tom]));
            Assert.That(await this.LibrariesOf(book), Is.EqualTo(new[] { this.jane }));
            Assert.That(await this.SeriesId(await this.BookId(newVolume)), Is.EqualTo(await this.SeriesId(book)));
        });
    }

    /// <summary>
    /// Tests that changed profiles only receive books that are imported afterwards.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ScanStorage_UsesChangedProfiles_ForLaterBooks()
    {
        var storage = await this.AddStorage(this.jane);
        var (oldTitle, newTitle) = ("Old".Unique(), "New".Unique());
        await this.WriteCloudFile(oldTitle);
        await this.storages.ScanStorageForBooks(storage);

        await this.storages.SetProfiles(storage.Id, [this.tom]);
        await this.WriteCloudFile(newTitle);
        await this.storages.ScanStorageForBooks(storage);

        Assert.Multiple(async () =>
        {
            Assert.That((await this.storages.GetStorage(storage.Id))!.Profiles.Select(x => x.Id), Is.EqualTo(new[] { this.tom }));
            Assert.That(await this.LibrariesOf(await this.BookId(oldTitle)), Is.EqualTo(new[] { this.jane }));
            Assert.That(await this.LibrariesOf(await this.BookId(newTitle)), Is.EqualTo(new[] { this.tom }));
        });
    }

    /// <summary>
    /// Tests that a scan adds an existing book with the same file, but only lists a different file as failed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ScanStorage_HandlesExistingBooks()
    {
        var storage = await this.AddStorage(this.tom);
        var (sameTitle, conflictTitle) = ("Same".Unique(), "Conflict".Unique());
        await this.WriteCloudFile(sameTitle);
        await this.WriteCloudFile(conflictTitle);
        var same = await this.books.ImportBookAsync(CreateFile(sameTitle, sameTitle), this.jane);
        var conflict = await this.books.ImportBookAsync(CreateFile(conflictTitle, $"{conflictTitle} other"), this.jane);

        await this.storages.ScanStorageForBooks(storage);

        var failedImports = await this.storages.GetFailedImports(storage.Id, 1, 10);
        Assert.Multiple(async () =>
        {
            Assert.That(await this.LibrariesOf(same.ImportedBooks.Single().Id), Is.EquivalentTo([this.jane, this.tom]));
            Assert.That(await this.LibrariesOf(conflict.ImportedBooks.Single().Id), Is.EqualTo(new[] { this.jane }));
            Assert.That(failedImports!.TotalCount, Is.EqualTo(1));
        });

        // replacing the file resolves the conflict
        await this.storages.RetryFailedImports(storage, [failedImports!.Items.Single().Id], duplicateHandling: DuplicateHandlingDTO.ReplaceFile);
        Assert.That(await this.LibrariesOf(conflict.ImportedBooks.Single().Id), Is.EquivalentTo([this.jane, this.tom]));
    }

    /// <summary>
    /// Tests that a storage always needs a profile.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SetProfiles_Validates()
    {
        var storage = await this.AddStorage(this.jane);

        await Assert.ThrowsAsync<ArgumentException>(() => this.storages.SetProfiles(storage.Id, []));
        await Assert.ThrowsAsync<ArgumentException>(() => this.storages.SetProfiles(storage.Id, [Guid.NewGuid()]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => this.storages.SetProfiles(Guid.NewGuid(), [this.jane]));
        Assert.That((await this.storages.GetStorage(storage.Id))!.Profiles, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// Tests that a new storage belongs to the profile that adds it, and that signing in again doesn't change this.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddStorage_UsesCurrentProfile()
    {
        var email = "owner".Unique();
        var files = Substitute.For<ICloudStorage>();
        files.FullPath(Arg.Any<CloudStorageDTO>(), Arg.Any<string>()).Returns("rclone.conf");
        var oneDrive = new OneDriveLogic(this.dbContextFactory, this.mapper, new KapitelShelfSettings(), Substitute.For<ICloudStoragesLogic>(), files);

        await oneDrive.SaveStorage(email, "Owner", "config", this.jane);
        await oneDrive.SaveStorage(email, "Owner", "config", this.tom);

        using var context = this.CreateContext();
        var profiles = await context.CloudStorageProfiles
            .Where(x => x.Storage.CloudOwnerEmail == email)
            .Select(x => x.UserId)
            .ToListAsync();
        Assert.That(profiles, Is.EqualTo(new[] { this.jane }));
    }

    private static CreateBookDTO CreateDto(string title, string? author = null) => new()
    {
        Title = title,
        Description = string.Empty,
        Authors = author is null ? [] : [new CreateAuthorDTO { FirstName = "J", LastName = author }],
    };

    private static BookDTO CreateBookDto(string title, string? author = null) => new()
    {
        Title = title,
        Description = string.Empty,
        Series = new SeriesDTO { Name = title },
        Authors = author is null ? [] : [new AuthorDTO { FirstName = "J", LastName = author }],
    };

    private static IFormFile CreateFile(string title, string content) =>
        System.Text.Encoding.UTF8.GetBytes(content).ToFile($"{title}.epub");

    private KapitelShelfDBContext CreateContext() => new(this.dbOptions);

    private void SetupParse(string title, string author) =>
        this.bookParserManager.Parse(Arg.Any<IFormFile>()).Returns(new BookParsingResult { Book = CreateBookDto(title, author) });

    private async Task<Guid> AddProfile(string name)
    {
        using var context = this.CreateContext();
        var profile = new UserModel { Username = name.Unique() };
        context.Profiles.Add(profile);
        await context.SaveChangesAsync();
        return profile.Id;
    }

    private async Task<Guid> CreateBook(string title, Guid userId, string? author = null, string? series = null, int number = 0)
    {
        var dto = CreateDto(title, author);
        dto.Series = new CreateSeriesDTO { Name = series ?? title };
        dto.SeriesNumber = number;
        return (await this.books.CreateBookAsync(dto, userId: userId))!.Id;
    }

    private Task CreateBookWithMetadata(string name, string series, Guid userId)
    {
        var dto = CreateDto("Book".Unique(), name);
        dto.Series = new CreateSeriesDTO { Name = series };
        dto.Categories = [new CreateCategoryDTO { Name = name }];
        dto.Tags = [new CreateTagDTO { Name = name }];
        return this.books.CreateBookAsync(dto, userId: userId);
    }

    private async Task<CloudStorageDTO> AddStorage(params Guid[] userIds)
    {
        using var context = this.CreateContext();
        var storage = new CloudStorageModel
        {
            CloudOwnerEmail = "owner".Unique(),
            CloudOwnerName = "owner",
            RCloneConfig = "rclone.conf",
            IsDownloaded = true,
        };
        context.CloudStorages.Add(storage);
        context.CloudStorageProfiles.AddRange(userIds.Select(x => new CloudStorageProfileModel { Storage = storage, UserId = x }));
        await context.SaveChangesAsync();
        return this.mapper.CloudStorageModelToCloudStorageDto(storage);
    }

    private Task WriteCloudFile(string title) => File.WriteAllTextAsync(Path.Combine(this.cloudDirectory, $"{title}.epub"), title);

    private async Task<Guid> BookId(string title)
    {
        using var context = this.CreateContext();
        return (await context.Books.SingleAsync(x => x.Title == title)).Id;
    }

    private async Task<List<Guid>> LibrariesOf(Guid bookId)
    {
        using var context = this.CreateContext();
        return await context.LibrarySeries.Where(x => x.Series.Books.Any(b => b.Id == bookId)).Select(x => x.UserId).ToListAsync();
    }

    private async Task<Guid> SeriesId(Guid bookId)
    {
        using var context = this.CreateContext();
        return (await context.Books.SingleAsync(x => x.Id == bookId)).SeriesId;
    }

    private Task<Api.DTOs.PagedResult<SeriesDTO>> GetSeries(Guid? libraryUserId, int pageSize = 10) =>
        this.series.GetSeriesAsync(1, pageSize, SeriesSortByDTO.Default, SortDirectionDTO.Desc, null, libraryUserId);
}
