// <copyright file="BooksLogicTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Ai;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.BookParser;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Reader;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Exceptions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.MetadataScraper;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.CloudStorage;
using KapitelShelf.Data.Models.User;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Unit tests for the BooksLogic class.
/// </summary>
[TestFixture]
public class BooksLogicTests
{
    private PostgreSqlContainer postgres;

    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private IDbContextFactory<KapitelShelfDBContext> dbContextFactory;
    private Mapper mapper;
    private IBookParserManager bookParserManager;
    private IBookStorage bookStorage;
    private IMetadataScraperManager metadataScraperManager;
    private INotificationsLogic notificationsLogic;
    private IAiManager aiManager;
    private ICategoriesLogic categoriesLogic;
    private ITagsLogic tagsLogic;
    private BooksLogic testee;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16.8")
            .WithDatabase("kapitelshelf")
            .WithUsername("kapitelshelf")
            .WithPassword("kapitelshelf")
            .Build();

        await this.postgres.StartAsync();
    }

    /// <summary>
    /// Teardown database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup() => await this.postgres.DisposeAsync();

    /// <summary>
    /// Sets up the testee and fakes before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        this.dbOptions = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;

        // datamigrations
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            await context.Database.MigrateAsync();
        }

        this.dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        this.dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new KapitelShelfDBContext(this.dbOptions)));

        this.mapper = Testhelper.CreateMapper();

        this.bookParserManager = Substitute.For<IBookParserManager>();
        this.bookStorage = Substitute.For<IBookStorage>();
        this.metadataScraperManager = Substitute.For<IMetadataScraperManager>();
        this.notificationsLogic = Substitute.For<INotificationsLogic>();
        this.aiManager = Substitute.For<IAiManager>();
        this.categoriesLogic = Substitute.For<ICategoriesLogic>();
        this.tagsLogic = Substitute.For<ITagsLogic>();
        this.testee = new BooksLogic(
            this.dbContextFactory,
            this.mapper,
            this.bookParserManager,
            this.bookStorage,
            this.metadataScraperManager,
            this.notificationsLogic,
            this.aiManager,
            this.categoriesLogic,
            this.tagsLogic);
    }

    /// <summary>
    /// Tests GetBooksAsync returns paged results and correct total count.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBooksAsync_ReturnsPagedResult()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_GetBooks".Unique(),
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);

            var token = Guid.NewGuid().ToString("N");

            for (var i = 1; i <= 15; i++)
            {
                context.Books.Add(new BookModel
                {
                    Id = Guid.NewGuid(),
                    Title = $"Book_{i:000}_{token}",
                    Description = "Description",
                    Series = series,
                    PageNumber = i,
                    UpdatedAt = DateTime.UtcNow,
                });
            }

            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetBooksAsync(
            page: 2,
            pageSize: 10,
            sortBy: BookSortByDTO.Default,
            sortDir: SortDirectionDTO.Asc,
            filter: null);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.EqualTo(10));
        });
    }

    /// <summary>
    /// Tests GetBooksAsync includes UserMetadata with ratings.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBooksAsync_ReturnsBooks_WithUserMetadata_Async()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_WithMetadata".Unique(),
        };

        var title = "Book_WithMetadata".Unique();
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = "Test book",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetBooksAsync(
            page: 1,
            pageSize: 100,
            sortBy: BookSortByDTO.Default,
            sortDir: SortDirectionDTO.Desc,
            filter: title); // use filter to force correct book to be returned

        // Assert
        Assert.That(result.Items, Is.Not.Null);
        var returnedBook = result.Items.FirstOrDefault(x => x.Id == book.Id);
        Assert.That(returnedBook, Is.Not.Null);
        Assert.That(returnedBook!.UserMetadata, Is.Not.Null);
    }

    /// <summary>
    /// Tests GetBooksAsync applies filter and returns only matching results.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBooksAsync_AppliesFilter()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_Filter".Unique(),
        };

        var matchToken = $"Match_{Guid.NewGuid():N}";
        var otherToken = $"Other_{Guid.NewGuid():N}";

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);

            context.Books.Add(new BookModel
            {
                Id = Guid.NewGuid(),
                Title = $"My {matchToken} Book",
                Description = "Description",
                Series = series,
                UpdatedAt = DateTime.UtcNow,
            });

            context.Books.Add(new BookModel
            {
                Id = Guid.NewGuid(),
                Title = $"My {otherToken} Book",
                Description = "Description",
                Series = series,
                UpdatedAt = DateTime.UtcNow,
            });

            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetBooksAsync(
            page: 1,
            pageSize: 10,
            sortBy: BookSortByDTO.Default,
            sortDir: SortDirectionDTO.Asc,
            filter: matchToken);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.GreaterThanOrEqualTo(1));
        });
    }

    /// <summary>
    /// Tests GetBookByIdAsync returns book when found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBookByIdAsync_ReturnsBook_WhenFound()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "BookById".Unique(),
            Description = "Description",
            PageNumber = 2,
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        // Execute
        var result = await this.testee.GetBookByIdAsync(book.Id, null);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Title, Is.EqualTo(book.Title));
            Assert.That(result.Description, Is.EqualTo(book.Description));
            Assert.That(result.PageNumber, Is.EqualTo(book.PageNumber));
        });
    }

    /// <summary>
    /// Tests GetBookByIdAsync returns null when not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBookByIdAsync_ReturnsNull_WhenNotFound()
    {
        // Execute
        var result = await this.testee.GetBookByIdAsync(Guid.NewGuid(), null);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests SearchBySearchterm returns empty, when the searchterm is whitespace.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SearchBySearchterm_ReturnsEmpty_WhenSearchtermIsNullOrWhitespace()
    {
        // Execute
        var empty = await this.testee.Search(" ", 1, 10);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(empty.TotalCount, Is.Zero);
            Assert.That(empty.Items, Is.Empty);
        });
    }

    /// <summary>
    /// Tests SearchBySearchterm returns a paged result, when a matching exists.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SearchBySearchterm_ReturnsPagedResult_WhenMatchingExists()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Example".Unique(),
            Description = "Description",
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.Search(book.Title, 1, 10);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.TotalCount, Is.EqualTo(1));
            Assert.That(result.Items, Has.Count.EqualTo(1));
        });
        Assert.That(result.Items[0].Title, Is.EqualTo(book.Title));
    }

    /// <summary>
    /// Tests MarkBookAsVisited adds a new entry if none exists.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBookByIdAsync_AddsVisitedBook_WhenNoneExists()
    {
        // Setup
        var userId = Guid.NewGuid();
        var bookId = Guid.NewGuid();
        var user = new UserModel
        {
            Id = userId,
            Username = "User1".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = bookId,
            Title = "MarkVisitedTest".Unique(),
            Description = "Description",
            SeriesId = series.Id,
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        // Execute
        var result = await this.testee.GetBookByIdAsync(bookId, userId);

        // Assert
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var visited = context.VisitedBooks.FirstOrDefault(x => x.BookId == bookId && x.UserId == userId);
            Assert.That(visited, Is.Not.Null);
            Assert.That(visited.VisitedAt, Is.Not.EqualTo(default(DateTime)));
        }
    }

    /// <summary>
    /// Tests MarkBookAsVisited updates VisitedAt if entry exists.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBookByIdAsync_UpdatesVisitedAt_WhenEntryExists()
    {
        // Setup
        var userId = Guid.NewGuid();
        var bookId = Guid.NewGuid();
        var user = new UserModel
        {
            Id = userId,
            Username = "User1".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series2".Unique(),
        };
        var book = new BookModel
        {
            Id = bookId,
            Title = "MarkVisitedUpdate".Unique(),
            Description = "Description",
            SeriesId = series.Id,
        };

        var oldTime = DateTime.UtcNow.AddDays(-1);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.Add(book);
            context.VisitedBooks.Add(new VisitedBooksModel
            {
                BookId = bookId,
                UserId = userId,
                VisitedAt = oldTime,
            });
            context.SaveChanges();
        }

        // Execute
        var result = await this.testee.GetBookByIdAsync(bookId, userId);

        // Assert
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var visited = context.VisitedBooks.FirstOrDefault(x => x.BookId == bookId && x.UserId == userId);
            Assert.That(visited, Is.Not.Null);
            Assert.That(visited.VisitedAt, Is.GreaterThan(oldTime));
        }
    }

#pragma warning disable CS0618 // Exercise the legacy CurrentPage API field.
    /// <summary>
    /// Tests MarkBookAsReading creates a reading entry and returns its location.
    /// </summary>
    /// <param name="currentSection">The optional section to save.</param>
    /// <param name="currentPage">The optional page to save.</param>
    /// <returns>A task.</returns>
    [TestCase(null, null)]
    [TestCase(2, 7)]
    public async Task MarkBookAsReading_AddsReadingBook_WhenNoneExists(int? currentSection, int? currentPage)
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "ReadingUser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "ReadingBook".Unique(),
            Description = "Description",
            Series = new SeriesModel { Id = Guid.NewGuid(), Name = "ReadingSeries".Unique() },
        };
        var readingLocation = currentSection.HasValue
            ? new ReadingLocationDTO { CurrentSection = currentSection.Value, CurrentPage = currentPage!.Value }
            : null;

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var beforeReading = DateTime.UtcNow.AddSeconds(-1);

        // Execute
        var result = await this.testee.MarkBookAsReading(book.Id, user.Id, readingLocation);

        // Assert
        Assert.That(result, Is.Not.Null);
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.ReadingBooks.SingleAsync(x => x.BookId == book.Id && x.UserId == user.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result!.BookId, Is.EqualTo(book.Id));
            Assert.That(result.UserId, Is.EqualTo(user.Id));
            Assert.That(result.CurrentSection, Is.EqualTo(currentSection ?? 0));
            Assert.That(result.CurrentPage, Is.EqualTo(currentPage ?? 0));
            Assert.That(saved.CurrentSection, Is.EqualTo(currentSection ?? 0));
            Assert.That(saved.CurrentPage, Is.EqualTo(currentPage ?? 0));
            Assert.That(saved.LastReadAt, Is.GreaterThanOrEqualTo(beforeReading));
            Assert.That(saved.LastReadAt, Is.LessThanOrEqualTo(DateTime.UtcNow));
        });
    }

    /// <summary>
    /// Tests MarkBookAsReading refreshes an existing entry and only replaces its location when supplied.
    /// </summary>
    /// <param name="currentSection">The optional section to save.</param>
    /// <param name="currentPage">The optional page to save.</param>
    /// <returns>A task.</returns>
    [TestCase(null, null)]
    [TestCase(4, 12)]
    [TestCase(0, 0)]
    public async Task MarkBookAsReading_UpdatesExistingReadingBook(int? currentSection, int? currentPage)
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "ReadingUpdateUser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "ReadingUpdateBook".Unique(),
            Description = "Description",
            Series = new SeriesModel { Id = Guid.NewGuid(), Name = "ReadingUpdateSeries".Unique() },
        };
        var oldTime = DateTime.UtcNow.AddDays(-1);
        var readingBook = new ReadingBooksModel
        {
            Id = Guid.NewGuid(),
            BookId = book.Id,
            UserId = user.Id,
            LastReadAt = oldTime,
            CurrentSection = 2,
            CurrentPage = 7,
            ContentOffset = 120,
        };
        var readingLocation = currentSection.HasValue
            ? new ReadingLocationDTO { CurrentSection = currentSection.Value, CurrentPage = currentPage!.Value, ContentOffset = 400 }
            : null;

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Books.Add(book);
            context.ReadingBooks.Add(readingBook);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.MarkBookAsReading(book.Id, user.Id, readingLocation);

        // Assert
        Assert.That(result, Is.Not.Null);
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.ReadingBooks.SingleAsync(x => x.BookId == book.Id && x.UserId == user.Id);
        Assert.Multiple(() =>
        {
            Assert.That(saved.Id, Is.EqualTo(readingBook.Id));
            Assert.That(saved.LastReadAt, Is.GreaterThan(oldTime));
            Assert.That(saved.CurrentSection, Is.EqualTo(currentSection ?? 2));
            Assert.That(saved.CurrentPage, Is.EqualTo(currentPage ?? 7));
            Assert.That(saved.ContentOffset, Is.EqualTo(readingLocation is null ? 120 : 400));
            Assert.That(result!.BookId, Is.EqualTo(book.Id));
            Assert.That(result.UserId, Is.EqualTo(user.Id));
            Assert.That(result.CurrentSection, Is.EqualTo(currentSection ?? 2));
            Assert.That(result.CurrentPage, Is.EqualTo(currentPage ?? 7));
            Assert.That(result.ContentOffset, Is.EqualTo(saved.ContentOffset));
        });
    }

    /// <summary>
    /// Tests MarkBookAsReading keeps reading positions separate for each book and user.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MarkBookAsReading_DoesNotChangeOtherBooksOrUsers()
    {
        // Setup
        var user1 = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "ReadingUser1".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var user2 = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "ReadingUser2".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var series = new SeriesModel { Id = Guid.NewGuid(), Name = "SeparateReadingSeries".Unique() };
        var book1 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "ReadingBook1".Unique(),
            Description = "Description",
            Series = series,
        };
        var book2 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "ReadingBook2".Unique(),
            Description = "Description",
            Series = series,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.AddRange(user1, user2);
            context.Books.AddRange(book1, book2);
            context.ReadingBooks.AddRange(
                new ReadingBooksModel { BookId = book1.Id, UserId = user1.Id, CurrentSection = 1, CurrentPage = 5 },
                new ReadingBooksModel { BookId = book2.Id, UserId = user2.Id, CurrentSection = 3, CurrentPage = 9 });
            await context.SaveChangesAsync();
        }

        var readingLocation = new ReadingLocationDTO { CurrentSection = 4, CurrentPage = 12 };

        // Execute
        var result = await this.testee.MarkBookAsReading(book1.Id, user2.Id, readingLocation);

        // Assert
        Assert.That(result, Is.Not.Null);
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.ReadingBooks
            .Where(x => x.BookId == book1.Id || x.BookId == book2.Id)
            .ToListAsync();
        Assert.That(saved, Has.Count.EqualTo(3));
        var otherUser = saved.Single(x => x.BookId == book1.Id && x.UserId == user1.Id);
        var otherBook = saved.Single(x => x.BookId == book2.Id && x.UserId == user2.Id);
        var newReadingBook = saved.Single(x => x.BookId == book1.Id && x.UserId == user2.Id);
        Assert.Multiple(() =>
        {
            Assert.That(otherUser.CurrentSection, Is.EqualTo(1));
            Assert.That(otherUser.CurrentPage, Is.EqualTo(5));
            Assert.That(otherUser.LastReadAt, Is.Null);
            Assert.That(otherBook.CurrentSection, Is.EqualTo(3));
            Assert.That(otherBook.CurrentPage, Is.EqualTo(9));
            Assert.That(otherBook.LastReadAt, Is.Null);
            Assert.That(newReadingBook.CurrentSection, Is.EqualTo(4));
            Assert.That(newReadingBook.CurrentPage, Is.EqualTo(12));
            Assert.That(result!.BookId, Is.EqualTo(book1.Id));
            Assert.That(result.UserId, Is.EqualTo(user2.Id));
        });
    }

#pragma warning restore CS0618

    /// <summary>
    /// Tests MarkBookAsReading returns null for an empty book id without accessing the database.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MarkBookAsReading_ReturnsNull_WhenBookIdEmpty()
    {
        // Execute
        var result = await this.testee.MarkBookAsReading(Guid.Empty, Guid.NewGuid(), null);

        // Assert
        Assert.That(result, Is.Null);
        await this.dbContextFactory.DidNotReceive().CreateDbContextAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Tests MarkBookAsReading returns null for a missing user id without accessing the database.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MarkBookAsReading_ReturnsNull_WhenUserIdNull()
    {
        // Execute
        var result = await this.testee.MarkBookAsReading(Guid.NewGuid(), null, null);

        // Assert
        Assert.That(result, Is.Null);
        await this.dbContextFactory.DidNotReceive().CreateDbContextAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Tests MarkBookAsReading returns null for an empty user id without accessing the database.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MarkBookAsReading_ReturnsNull_WhenUserIdEmpty()
    {
        // Execute
        var result = await this.testee.MarkBookAsReading(Guid.NewGuid(), Guid.Empty, null);

        // Assert
        Assert.That(result, Is.Null);
        await this.dbContextFactory.DidNotReceive().CreateDbContextAsync(Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// Tests SearchBySearchterm paginates correctly.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SearchBySearchterm_PaginatesCorrectly()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "ExampleSeries".Unique(),
        };

        var uniqueTitle = "Book".Unique();

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);

            for (int i = 1; i <= 15; i++)
            {
                var book = new BookModel
                {
                    Id = Guid.NewGuid(),
                    Title = $"{uniqueTitle} {i}",
                    Description = "Description",
                    SeriesId = series.Id,
                };
                context.Books.Add(book);
            }

            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.Search(uniqueTitle, page: 2, pageSize: 5);

        Assert.Multiple(() =>
        {
            // Assert
            Assert.That(result.Items, Has.Count.EqualTo(5));
        });
    }

    /// <summary>
    /// Tests CreateBookAsync returns null when input is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBookAsync_ReturnsNull_IfNull()
    {
        // Execute
        var result = await this.testee.CreateBookAsync(null!);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests CreateBookAsync throws if duplicate exists.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBookAsync_ThrowsOnDuplicate()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Duplicate".Unique(),
            Description = "Description",
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        var createDto = new CreateBookDTO
        {
            Title = book.Title,
            Categories = [],
            Tags = [],
        };

        // Execute
        var ex = await Assert.ThrowsAsync<DuplicateBookException>(() => this.testee.CreateBookAsync(createDto));

        // Assert
        Assert.That(ex!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
    }

    /// <summary>
    /// Tests CreateBookAsync creates a new book and sets all fields.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBookAsync_CreatesBook_WithAllAttributes()
    {
        // Setup
        var author = new CreateAuthorDTO
        {
            FirstName = "A".Unique(),
            LastName = "B".Unique(),
        };
        var category = new CreateCategoryDTO
        {
            Name = "Category".Unique(),
        };
        var tag = new CreateTagDTO
        {
            Name = "Tag".Unique(),
        };
        var series = new CreateSeriesDTO
        {
            Name = "Series".Unique(),
        };
        var createDto = new CreateBookDTO
        {
            Title = "NewBook".Unique(),
            Description = "Description",
            PageNumber = 42,
            ReleaseDate = new DateTime(2023, 1, 1).ToUniversalTime(),
            Authors = [author],
            Series = series,
            Categories = [category],
            Tags = [tag],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Title, Is.EqualTo(createDto.Title));
            Assert.That(result.Description, Is.EqualTo(createDto.Description));
            Assert.That(result.PageNumber, Is.EqualTo(createDto.PageNumber));
            Assert.That(result.ReleaseDate, Is.EqualTo(createDto.ReleaseDate));
            Assert.That(result.Authors.Single().FirstName, Is.EqualTo(author.FirstName));
            Assert.That(result.Authors.Single().LastName, Is.EqualTo(author.LastName));
            Assert.That(result.Series, Is.Not.Null);
            Assert.That(result.Series!.Name, Is.EqualTo(series.Name));
            Assert.That(result.Categories, Has.Count.EqualTo(1));
            Assert.That(result.Categories![0].Name, Is.EqualTo(category.Name));
            Assert.That(result.Tags, Has.Count.EqualTo(1));
            Assert.That(result.Tags![0].Name, Is.EqualTo(tag.Name));
        });
    }

    /// <summary>
    /// Tests that CreateBookAsync sets the series to the title when the series is not provided.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task CreateBookAsync_SetsSeriesToTitle_WhenSeriesNotSet()
    {
        // Setup
        var createDto = new CreateBookDTO
        {
            Title = "BookTitle".Unique(),
            Description = "Description",
            Series = null,
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Series, Is.Not.Null);
        Assert.That(result.Series!.Name, Is.EqualTo(createDto.Title));
    }

    /// <summary>
    /// Tests that CreateBookAsync reuses an existing series if the name matches.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task CreateBookAsync_UsesExistingSeries_WhenSeriesExists()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "BookSeries".Unique(),
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            await context.SaveChangesAsync();
        }

        var createDto = new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Series = new CreateSeriesDTO
            {
                Name = series.Name,
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result.Series?.Id, Is.EqualTo(series.Id));
    }

    /// <summary>
    /// Tests that CreateBookAsync reuses an existing author if the name matches.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task CreateBookAsync_UsesExistingAuthor_WhenAuthorExists()
    {
        // Setup
        var author = new AuthorModel
        {
            Id = Guid.NewGuid(),
            FirstName = "Jane".Unique(),
            LastName = "Doe".Unique(),
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Authors.Add(author);
            await context.SaveChangesAsync();
        }

        var createDto = new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Authors =
            [
                new CreateAuthorDTO
                {
                    FirstName = author.FirstName,
                    LastName = author.LastName,
                },
            ],
            Series = new CreateSeriesDTO
            {
                Name = "Series".Unique(),
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
    }

    /// <summary>
    /// Tests that CreateBookAsync reuses existing categories.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task CreateBookAsync_UsesExistingCategories()
    {
        // Setup
        var category = new CategoryModel
        {
            Id = Guid.NewGuid(),
            Name = "Category1".Unique(),
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Categories.Add(category);
            await context.SaveChangesAsync();
        }

        var createDto = new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Series = new CreateSeriesDTO
            {
                Name = "Series".Unique(),
            },
            Categories = [
                new CreateCategoryDTO
                {
                    Name = category.Name,
                },
            ],
            Tags = [],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
    }

    /// <summary>
    /// Tests that CreateBookAsync reuses existing tags.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task CreateBookAsync_UsesExistingTags()
    {
        // Setup
        var tag = new TagModel
        {
            Id = Guid.NewGuid(),
            Name = "Tag1".Unique(),
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Tags.Add(tag);
            await context.SaveChangesAsync();
        }

        var createDto = new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Series = new CreateSeriesDTO
            {
                Name = "Series".Unique(),
            },
            Categories = [],
            Tags = [
                new CreateTagDTO
                {
                    Name = tag.Name,
                },
            ],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
    }

    /// <summary>
    /// Tests UpdateBookAsync throws if duplicate exists.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateBookAsync_ThrowsOnDuplicate()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book1 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book1".Unique(),
            Description = "Description1",
            SeriesId = series.Id,
        };
        var book2 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book2".Unique(),
            Description = "Description2",
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book1);
            context.Books.Add(book2);
            context.SaveChanges();
        }

        var dto = new BookDTO
        {
            Id = book1.Id,
            Title = book2.Title,
            Categories = [],
            Tags = [],
        };

        // Execute
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => this.testee.UpdateBookAsync(book1.Id, dto));

        // Assert
        Assert.That(ex!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
    }

    /// <summary>
    /// Tests UpdateBookAsync throws ArgumentNullException if Series is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateBookAsync_ThrowsArgumentNullException_IfSeriesIsNull()
    {
        // Setup
        // Setup
        var id = Guid.NewGuid();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Old".Unique(),
            Description = "OldDesc",
            PageNumber = 100,
            ReleaseDate = new DateTime(2000, 1, 1).ToUniversalTime(),
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = "Title".Unique(),

            // intentionally set Series to null
            Series = null,

            Authors =
            [
                new AuthorDTO
                {
                    FirstName = "First".Unique(),
                    LastName = "Last".Unique(),
                },
            ],
            Categories = [],
            Tags = [],
        };

        // Execute and Assert
        var ex = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        {
            await this.testee.UpdateBookAsync(id, bookDto);
        });

        Assert.Multiple(() =>
        {
            Assert.That(ex.ParamName, Is.EqualTo("Series"));
            Assert.That(ex.Message, Does.Contain("Series cannot be null"));
        });
    }

    /// <summary>
    /// Tests UpdateBookAsync returns null if book not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateBookAsync_ReturnsNull_IfNotFound()
    {
        // Setup
        var dto = new BookDTO
        {
            Id = Guid.NewGuid(),
            Title = "NotFound".Unique(),
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(dto.Id, dto);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests UpdateBookAsync updates all attributes.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateBookAsync_UpdatesBook_AllAttributes()
    {
        // Setup
        var id = Guid.NewGuid();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Old".Unique(),
            Description = "OldDesc",
            PageNumber = 100,
            ReleaseDate = new DateTime(2000, 1, 1).ToUniversalTime(),
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        var author = new AuthorDTO
        {
            FirstName = "X".Unique(),
            LastName = "Y".Unique(),
        };
        var category = new CategoryDTO
        {
            Name = "C1".Unique(),
        };
        var tag = new TagDTO
        {
            Name = "T1".Unique(),
        };
        var cover = new FileInfoDTO
        {
            FilePath = "/cover.png",
            FileSizeBytes = 123,
            MimeType = "image/png",
            Sha256 = "hash",
        };
        var location = new LocationDTO
        {
            Type = LocationTypeDTO.KapitelShelf,
            Url = "url",
            FileInfo = cover,
        };

        var updatedDto = new BookDTO
        {
            Id = id,
            Title = "NewTitle".Unique(),
            Description = "DescNew",
            PageNumber = 42,
            ReleaseDate = new DateTime(2025, 1, 1).ToUniversalTime(),
            Authors = [author],
            Series = new SeriesDTO
            {
                Name = "SeriesNew".Unique(),
            },
            Categories = [category],
            Tags = [tag],
            Cover = cover,
            Location = location,
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, updatedDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Title, Is.EqualTo(updatedDto.Title));
            Assert.That(result.Description, Is.EqualTo(updatedDto.Description));
            Assert.That(result.PageNumber, Is.EqualTo(updatedDto.PageNumber));
            Assert.That(result.ReleaseDate, Is.EqualTo(updatedDto.ReleaseDate));
            Assert.That(result.Authors.Single().FirstName, Is.EqualTo(author.FirstName));
            Assert.That(result.Authors.Single().LastName, Is.EqualTo(author.LastName));
            Assert.That(result.Series, Is.Not.Null);
            Assert.That(result.Series!.Name, Is.EqualTo(updatedDto.Series.Name));
            Assert.That(result.Categories, Has.Count.EqualTo(1));
            Assert.That(result.Categories![0].Name, Is.EqualTo(category.Name));
            Assert.That(result.Tags, Has.Count.EqualTo(1));
            Assert.That(result.Tags![0].Name, Is.EqualTo(tag.Name));
            Assert.That(result.Cover, Is.Not.Null);
            Assert.That(result.Cover!.FilePath, Is.EqualTo(cover.FilePath));
            Assert.That(result.Location, Is.Not.Null);
            Assert.That(result.Location!.Type, Is.EqualTo(location.Type));
        });
    }

    /// <summary>
    /// Tests that UpdateBookAsync deletes the author if author is set to null.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task UpdateBookAsync_RemovesAuthors_WhenAuthorsEmpty()
    {
        // Setup
        var id = Guid.NewGuid();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Book".Unique(),
            Description = "Description",
            Authors =
            [
                new BookAuthorModel
                {
                    Author = new AuthorModel
                    {
                        FirstName = "Jane".Unique(),
                        LastName = "Doe".Unique(),
                    },
                },
            ],
            Categories = [],
            Tags = [],
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = book.Title,
            Description = "Description",
            Authors = [],
            Series = new SeriesDTO
            {
                Id = series.Id,
                Name = series.Name,
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, bookDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.BookAuthors.Where(x => x.BookId == id), Is.Empty);
        }
    }

    /// <summary>
    /// Tests that UpdateBookAsync deletes the cover if cover is set to null.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task UpdateBookAsync_RemovesCover_WhenCoverNull()
    {
        // Setup
        var id = Guid.NewGuid();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Book".Unique(),
            Description = "Description",
            Cover = new FileInfoModel
            {
                FilePath = "cover.png",
                MimeType = "image/png",
                Sha256 = "hash",
                FileSizeBytes = 123,
            },
            Categories = [],
            Tags = [],
            SeriesId = series.Id,
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = book.Title,
            Description = "Description",
            Cover = null,
            Series = new SeriesDTO
            {
                Id = series.Id,
                Name = series.Name,
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, bookDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Books.Single(x => x.Id == id).Cover, Is.Null);
        }
    }

    /// <summary>
    /// Tests that UpdateBookAsync deletes the location if location is set to null.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task UpdateBookAsync_RemovesLocation_WhenLocationNull()
    {
        // Setup
        var id = Guid.NewGuid();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Book".Unique(),
            Description = "Description",
            Location = new LocationModel
            {
                Url = "url",
            },
            Categories = [],
            Tags = [],
            SeriesId = series.Id,
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = book.Title,
            Description = "Description",
            Location = null,
            Series = new SeriesDTO
            {
                Id = series.Id,
                Name = series.Name,
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, bookDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Books.Single(x => x.Id == id).Location, Is.Null);
        }
    }

    /// <summary>
    /// Tests that UpdateBookAsync deletes categories if not present in DTO.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task UpdateBookAsync_RemovesCategories_WhenCategoriesRemoved()
    {
        // Setup
        var id = Guid.NewGuid();
        var category = new CategoryModel
        {
            Name = "Category".Unique(),
        };
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Book".Unique(),
            Description = "Description",
            Categories = [
                new BookCategoryModel
                {
                    Category = category,
                },
            ],
            Tags = [],
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Categories.Add(category);
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = book.Title,
            Description = "Description",
            Series = new SeriesDTO
            {
                Id = series.Id,
                Name = series.Name,
            },
            Categories = [],
            Tags = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, bookDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Books.Single(x => x.Id == id).Categories, Is.Empty);
        }
    }

    /// <summary>
    /// Tests that UpdateBookAsync deletes tags if not present in DTO.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task UpdateBookAsync_RemovesTags_WhenTagsRemoved()
    {
        // Setup
        var id = Guid.NewGuid();
        var tag = new TagModel
        {
            Name = "Tag".Unique(),
        };
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = id,
            Title = "Book".Unique(),
            Description = "Description",
            Tags = [
                new BookTagModel
                {
                    Tag = tag,
                },
            ],
            Categories = [],
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Tags.Add(tag);
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var bookDto = new BookDTO
        {
            Id = id,
            Title = book.Title,
            Description = "Description",
            Series = new SeriesDTO
            {
                Id = series.Id,
                Name = series.Name,
            },
            Tags = [],
            Categories = [],
        };

        // Execute
        var result = await this.testee.UpdateBookAsync(id, bookDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Books.Single(x => x.Id == id).Tags, Is.Empty);
        }
    }

    /// <summary>
    /// Tests DeleteBookAsync removes a book and returns DTO.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteBookAsync_RemovesBook_AndReturnsDto()
    {
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series1".Unique(),
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "DeleteMe".Unique(),
            Description = "Description",
            SeriesId = series.Id,
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            context.SaveChanges();
        }

        // Execute
        var result = await this.testee.DeleteBookAsync(book.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Title, Is.EqualTo(book.Title));
    }

    /// <summary>
    /// Tests DeleteBookAsync returns null if book not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteBookAsync_ReturnsNull_IfNotFound()
    {
        // Execute
        var result = await this.testee.DeleteBookAsync(Guid.NewGuid());

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests that DeleteBookAsync returns null if the book does not exist.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the test finishes.</returns>
    [Test]
    public async Task DeleteBookAsync_ReturnsNull_IfBookDoesNotExist()
    {
        // Setup: use random ID
        var id = Guid.NewGuid();

        // Execute
        var result = await this.testee.DeleteBookAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests DeleteBooksAsync deletes all requested books and their files.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_DeletesAllRequestedBooks_AndDeletesFiles()
    {
        // Setup
        var seriesId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries".Unique(),
        };

        var book1Id = Guid.NewGuid();
        var book2Id = Guid.NewGuid();

        var book1 = new BookModel
        {
            Id = book1Id,
            Title = "DeleteBooks_Book1".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        var book2 = new BookModel
        {
            Id = book2Id,
            Title = "DeleteBooks_Book2".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.AddRange(book1, book2);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([book1Id, book2Id]);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(book1Id);
        this.bookStorage.Received(1).DeleteDirectory(book2Id);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == book1Id), Is.False);
                Assert.That(context.Books.Any(x => x.Id == book2Id), Is.False);
            });

            // our series should be removed by CleanupDatabase because it became orphaned
            Assert.That(context.Series.Any(x => x.Id == seriesId), Is.False);
        }
    }

    /// <summary>
    /// Tests DeleteBooksAsync ignores unknown ids and still deletes existing books.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_IgnoresUnknownIds_AndDeletesExisting()
    {
        // Setup
        var seriesId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries_UnknownIds".Unique(),
        };

        var existingBookId = Guid.NewGuid();
        var unknownId = Guid.NewGuid();

        var existingBook = new BookModel
        {
            Id = existingBookId,
            Title = "DeleteBooks_Existing".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(existingBook);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([existingBookId, unknownId]);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(existingBookId);
        this.bookStorage.DidNotReceive().DeleteDirectory(unknownId);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == existingBookId), Is.False);
                Assert.That(context.Series.Any(x => x.Id == seriesId), Is.False);
            });
        }
    }

    /// <summary>
    /// Tests DeleteBooksAsync with an empty list does not delete any of the books created in this test.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_DoesNotDelete_WhenListIsEmpty()
    {
        // Setup
        var seriesId = Guid.NewGuid();
        var bookId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries_Empty".Unique(),
        };

        var book = new BookModel
        {
            Id = bookId,
            Title = "DeleteBooks_Keep".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([]);

        // Assert
        this.bookStorage.DidNotReceiveWithAnyArgs().DeleteDirectory(default);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == bookId), Is.True);
                Assert.That(context.Series.Any(x => x.Id == seriesId), Is.True);
            });
        }
    }

    /// <summary>
    /// Tests DeleteBooksAsync is idempotent: calling it twice does not throw and the book remains deleted.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_IsIdempotent()
    {
        // Setup
        var seriesId = Guid.NewGuid();
        var bookId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries_Idempotent".Unique(),
        };

        var book = new BookModel
        {
            Id = bookId,
            Title = "DeleteBooks_Idempotent".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([bookId]);
        await this.testee.DeleteBooksAsync([bookId]);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(bookId);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == bookId), Is.False);
                Assert.That(context.Series.Any(x => x.Id == seriesId), Is.False);
            });
        }
    }

    /// <summary>
    /// Tests DeleteBooksAsync only deletes the requested books and keeps others.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_DoesNotDeleteOtherBooks()
    {
        // Setup
        var seriesId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries_Preserve".Unique(),
        };

        var toDeleteId = Guid.NewGuid();
        var toKeepId = Guid.NewGuid();

        var toDelete = new BookModel
        {
            Id = toDeleteId,
            Title = "DeleteBooks_Delete".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        var toKeep = new BookModel
        {
            Id = toKeepId,
            Title = "DeleteBooks_Keep".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.AddRange(toDelete, toKeep);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([toDeleteId]);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(toDeleteId);
        this.bookStorage.DidNotReceive().DeleteDirectory(toKeepId);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == toDeleteId), Is.False);
                Assert.That(context.Books.Any(x => x.Id == toKeepId), Is.True);
            });

            // series must still exist because one book remains
            Assert.That(context.Series.Any(x => x.Id == seriesId), Is.True);
        }
    }

    /// <summary>
    /// Tests DeleteBooksAsync handles duplicate ids in input gracefully (file delete called once).
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DeleteBooksAsync_HandlesDuplicateIdsInInput()
    {
        // Setup
        var seriesId = Guid.NewGuid();
        var bookId = Guid.NewGuid();

        var series = new SeriesModel
        {
            Id = seriesId,
            Name = "DeleteBooksSeries_DuplicateIds".Unique(),
        };

        var book = new BookModel
        {
            Id = bookId,
            Title = "DeleteBooks_DuplicateIds".Unique(),
            Description = "Description",
            SeriesId = seriesId,
            UpdatedAt = DateTime.UtcNow,
        };

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.DeleteBooksAsync([bookId, bookId, bookId]);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(bookId);

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Books.Any(x => x.Id == bookId), Is.False);
                Assert.That(context.Series.Any(x => x.Id == seriesId), Is.False);
            });
        }
    }

    /// <summary>
    /// Tests single book import works and returns correct DTO.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_ImportsSingleBook()
    {
        // Setup
        var file = Substitute.For<IFormFile>();
        var bookTitle = "SingleBook".Unique();
        var parsingResult = CreateParsingResult(bookTitle);

        this.bookParserManager.IsBulkFile(file).Returns(false);
        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO
        {
            FilePath = "/path/to/singlebook.pdf",
            FileSizeBytes = 123456,
            MimeType = "application/pdf",
            Sha256 = "sha256",
        }));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsBulkImport, Is.False);
            Assert.That(result.ImportedBooks, Has.Count.EqualTo(1));
        });
        Assert.Multiple(() =>
        {
            Assert.That(result.ImportedBooks[0].Title, Is.EqualTo(bookTitle));
            Assert.That(result.Errors, Is.Empty);
        });
        await this.bookStorage.Received().Save(Arg.Any<Guid>(), file);
    }

    /// <summary>
    /// Tests an estimated page number stays marked as estimated after the import.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_KeepsEstimatedPageNumber()
    {
        // Setup
        var file = Substitute.For<IFormFile>();
        var parsingResult = CreateParsingResult("EstimatedBook".Unique());
        parsingResult.Book.PageNumber = 350;
        parsingResult.Book.IsPageNumberEstimated = true;

        this.bookParserManager.IsBulkFile(file).Returns(false);
        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));
        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO
        {
            FilePath = "/path/to/estimated.epub".Unique(),
            FileSizeBytes = 123456,
            MimeType = "application/epub+zip",
            Sha256 = "sha256",
        }));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        using var context = new KapitelShelfDBContext(this.dbOptions);
        var book = await context.Books.SingleAsync(x => x.Id == result.ImportedBooks[0].Id);
        Assert.Multiple(() =>
        {
            Assert.That(book.PageNumber, Is.EqualTo(350));
            Assert.That(book.IsPageNumberEstimated, Is.True);
        });
    }

    /// <summary>
    /// Tests UpdateBookAsync only keeps the estimated mark while the page number is unchanged.
    /// </summary>
    /// <param name="wasEstimated">Whether the existing page number is estimated.</param>
    /// <param name="pageNumber">The updated page number.</param>
    /// <param name="isEstimated">Whether the updated page number is sent as estimated.</param>
    /// <param name="expected">Whether the page number is estimated afterwards.</param>
    /// <returns>A task.</returns>
    [TestCase(true, 350, true, true)]
    [TestCase(true, 350, false, false)]
    [TestCase(true, 360, true, false)]
    [TestCase(true, null, true, false)]
    [TestCase(false, 350, true, false)]
    public async Task UpdateBookAsync_UpdatesEstimatedPageNumber(bool wasEstimated, int? pageNumber, bool isEstimated, bool expected)
    {
        // Setup
        var series = new SeriesModel { Id = Guid.NewGuid(), Name = "Series".Unique() };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Estimated".Unique(),
            Description = "Description",
            PageNumber = 350,
            IsPageNumberEstimated = wasEstimated,
            SeriesId = series.Id,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.UpdateBookAsync(book.Id, new BookDTO
        {
            Id = book.Id,
            Title = book.Title,
            Description = book.Description,
            PageNumber = pageNumber,
            IsPageNumberEstimated = isEstimated,
            Series = new SeriesDTO { Name = series.Name },
        });

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result!.PageNumber, Is.EqualTo(pageNumber));
            Assert.That(result.IsPageNumberEstimated, Is.EqualTo(expected));
        });
    }

    /// <summary>
    /// Tests bulk import imports multiple books.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_ImportsBulkBooks()
    {
        // Setup
        var file = Substitute.For<IFormFile>();
        var book1Title = "BulkBook1".Unique();
        var book2Title = "BulkBook2".Unique();
        var parsingResults = new List<BookParsingResult>
        {
            CreateParsingResult(book1Title),
            CreateParsingResult(book2Title),
        };

        this.bookParserManager.IsBulkFile(file).Returns(true);
        this.bookParserManager.ParseBulk(file).Returns(Task.FromResult(parsingResults));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO()));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsBulkImport, Is.True);
            Assert.That(result.ImportedBooks, Has.Count.EqualTo(2));
        });
        Assert.Multiple(() =>
        {
            Assert.That(result.ImportedBooks.Any(b => b.Title == book1Title), Is.True);
            Assert.That(result.ImportedBooks.Any(b => b.Title == book2Title), Is.True);
            Assert.That(result.Errors, Is.Empty);
        });
    }

    /// <summary>
    /// Tests bulk import skips duplicate and adds error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_BulkImport_AddsError_OnDuplicate()
    {
        // Setup
        var file = Substitute.For<IFormFile>();

        // Simulate first import is duplicate, second succeeds
        var book1Title = "DuplicateBook".Unique();
        var book2Title = "AnotherBook".Unique();
        var parsingResults = new List<BookParsingResult>
        {
            CreateParsingResult(book1Title),
            CreateParsingResult(book2Title),
        };

        this.bookParserManager.IsBulkFile(file).Returns(true);
        this.bookParserManager.ParseBulk(file).Returns(Task.FromResult(parsingResults));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO()));

        // Insert "DuplicateBook" before to cause duplicate
        await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = book1Title,
            Description = "This is a duplicate book.",
            Categories = [],
            Tags = [],
            Series = new CreateSeriesDTO
            {
                Name = "TestSeries".Unique(),
            },
        });

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsBulkImport, Is.True);
            Assert.That(result.ImportedBooks.Any(b => b.Title == book2Title), Is.True);
            Assert.That(result.ImportedBooks.Any(b => b.Title == book1Title), Is.False);
            Assert.That(result.Errors, Has.Count.EqualTo(1));
        });
        Assert.That(result.Errors[0], Does.Contain(book1Title));

        _ = this.notificationsLogic.Received(1).AddNotification(
            "BookBulkImportFailed",
            titleArgs: Arg.Any<object[]>(),
            messageArgs: Arg.Any<object[]>(),
            type: NotificationTypeDto.Error,
            severity: NotificationSeverityDto.Medium,
            source: "Book Import",
            userId: null);
    }

    /// <summary>
    /// Tests single import returns error on duplicate.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_SingleImport_ReturnsError_OnDuplicate()
    {
        // Setup
        var file = Substitute.For<IFormFile>();
        var bookTitle = "SingleDuplicate".Unique();
        var parsingResult = CreateParsingResult(bookTitle);

        this.bookParserManager.IsBulkFile(file).Returns(false);
        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO()));

        // Insert first to create duplicate
        await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = bookTitle,
            Description = "This is a duplicate book.",
            Location = new CreateLocationDTO
            {
                Type = LocationTypeDTO.Physical,
            },
            Categories = [],
            Tags = [],
            Series = new CreateSeriesDTO
            {
                Name = "TestSeries".Unique(),
            },
        });

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsBulkImport, Is.False);
            Assert.That(result.ImportedBooks, Is.Empty);
            Assert.That(result.Errors, Has.Count.EqualTo(1));
        });
        Assert.That(result.Errors[0], Does.Contain(bookTitle));
    }

    /// <summary>
    /// Tests CreateBookFromParsingResult keeps original categories/tags when ai feature is disabled (indirect via ImportBookAsync).
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_SingleImport_DoesNotGenerateCategoriesTags_WhenFeatureDisabled()
    {
        // Setup
        var file = Substitute.For<IFormFile>();

        this.bookParserManager.IsBulkFile(file).Returns(false);

        var originalCategory = "OrigCat".Unique();
        var originalTag = "OrigTag".Unique();

        var parsingResult = CreateParsingResult(
            title: "Book".Unique(),
            categories: [originalCategory],
            tags: [originalTag]);

        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO
        {
            FilePath = "/path/book.pdf",
            FileSizeBytes = 1,
            MimeType = "application/pdf",
            Sha256 = "sha256",
        }));

        this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration).Returns(Task.FromResult(false));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result.ImportedBooks, Has.Count.EqualTo(1));
        var bookId = result.ImportedBooks[0].Id;

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var book = await context.Books
                .AsNoTracking()
                .Include(x => x.Categories).ThenInclude(x => x.Category)
                .Include(x => x.Tags).ThenInclude(x => x.Tag)
                .FirstAsync(x => x.Id == bookId);

            var cats = book.Categories.Select(x => x.Category.Name).ToList();
            var tags = book.Tags.Select(x => x.Tag.Name).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(cats, Is.EquivalentTo([originalCategory]));
                Assert.That(tags, Is.EquivalentTo([originalTag]));
            });
        }

        await this.aiManager.DidNotReceiveWithAnyArgs()
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(default!, default!);
    }

    /// <summary>
    /// Tests CreateBookFromParsingResult overwrites categories/tags when ai feature is enabled (indirect via ImportBookAsync).
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_SingleImport_GeneratesCategoriesTags_WhenFeatureEnabled()
    {
        // Setup
        var file = Substitute.For<IFormFile>();

        this.bookParserManager.IsBulkFile(file).Returns(false);

        var parsingResult = CreateParsingResult(
            title: "Book".Unique(),
            categories: ["OrigCat".Unique()],
            tags: ["OrigTag".Unique()]);

        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO
        {
            FilePath = "/path/book.pdf",
            FileSizeBytes = 1,
            MimeType = "application/pdf",
            Sha256 = "sha256",
        }));

        this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration).Returns(Task.FromResult(true));

        this.categoriesLogic.GetCategoriesAsync(1, 100, CategorySortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<CategoryDTO>
            {
                Items = [new CategoryDTO { Name = "LibraryCat".Unique() }],
                TotalCount = 1,
            }));

        this.tagsLogic.GetTagsAsync(1, 100, TagSortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<TagDTO>
            {
                Items = [new TagDTO { Name = "LibraryTag".Unique() }],
                TotalCount = 1,
            }));

        var genCats = new List<string> { "GenCat1".Unique(), "GenCat2".Unique() };
        var genTags = new List<string> { "GenTag1".Unique() };

        this.aiManager.GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(
                Arg.Any<string>(),
                Arg.Any<string>())
            .Returns(Task.FromResult<AiGenerateCategoriesTagsResultDTO?>(new AiGenerateCategoriesTagsResultDTO
            {
                Categories = genCats,
                Tags = genTags,
            }));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result.ImportedBooks, Has.Count.EqualTo(1));
        var bookId = result.ImportedBooks[0].Id;

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var book = await context.Books
                .AsNoTracking()
                .Include(x => x.Categories).ThenInclude(x => x.Category)
                .Include(x => x.Tags).ThenInclude(x => x.Tag)
                .FirstAsync(x => x.Id == bookId);

            var cats = book.Categories.Select(x => x.Category.Name).ToList();
            var tags = book.Tags.Select(x => x.Tag.Name).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(cats, Is.EquivalentTo(genCats));
                Assert.That(tags, Is.EquivalentTo(genTags));
            });
        }

        _ = this.aiManager.Received(1)
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(Arg.Any<string>(), Arg.Any<string>());
    }

    /// <summary>
    /// Tests that bulk import handles an empty result gracefully.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_BulkImport_HandlesEmptyParsingResult()
    {
        // Setup
        var file = Substitute.For<IFormFile>();

        this.bookParserManager.IsBulkFile(file).Returns(true);
        this.bookParserManager.ParseBulk(file).Returns(Task.FromResult(new List<BookParsingResult>()));

        this.bookStorage.Save(Arg.Any<Guid>(), Arg.Any<IFormFile>()).Returns(Task.FromResult(new FileInfoDTO()));

        // Execute
        var result = await this.testee.ImportBookAsync(file);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsBulkImport, Is.True);
            Assert.That(result.ImportedBooks, Is.Empty);
            Assert.That(result.Errors, Is.Empty);
        });
    }

    /// <summary>
    /// Tests ImportBookFromAsinAsync returns null if scraper returns no metadata.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookFromAsinAsync_ReturnsNull_WhenMetadataIsNull()
    {
        // Setup
        var asin = "TestAsin";

        var scraper = Substitute.For<IAmazonScraper>();
        scraper.ScrapeFromAsin(asin).Returns((MetadataDTO?)null);
        this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(scraper);

        // Execute
        var result = await this.testee.ImportBookFromAsinAsync(asin);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests ImportBookFromAsinAsync imports a new book successfully.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookFromAsinAsync_ImportsBook_WhenMetadataValid()
    {
        // Setup
        var asin = "TestAsin";
        var metadata = new MetadataDTO
        {
            Title = "AsinBook".Unique(),
            Authors = ["Jane Doe"],
            Series = "TestSeries",
        };

        var scraper = Substitute.For<IAmazonScraper>();
        scraper.ScrapeFromAsin(asin).Returns(metadata);
        this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(scraper);

        // Execute
        var result = await this.testee.ImportBookFromAsinAsync(asin);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.IsBulkImport, Is.False);
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.ImportedBooks, Has.Count.EqualTo(1));
        });
        Assert.That(result.ImportedBooks[0].Title, Is.EqualTo(metadata.Title));
    }

    /// <summary>
    /// Tests ImportBookFromAsinAsync adds an error when book is a duplicate.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookFromAsinAsync_AddsError_WhenDuplicate()
    {
        // Setup
        var asin = "TestAsin";
        var metadata = new MetadataDTO
        {
            Title = "DuplicateBook".Unique(),
            Authors = ["John Doe"],
            Series = "DupSeries",
        };

        var scraper = Substitute.For<IAmazonScraper>();
        scraper.ScrapeFromAsin(asin).Returns(metadata);
        this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(scraper);

        await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = metadata.Title,
            Description = "Duplicate",
            Categories = [],
            Tags = [],
            Series = new CreateSeriesDTO
            {
                Name = metadata.Series!,
            },
        });

        // Execute
        var result = await this.testee.ImportBookFromAsinAsync(asin);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.ImportedBooks, Is.Empty);
            Assert.That(result.Errors, Has.Count.EqualTo(1));
        });
        Assert.That(result.Errors[0], Does.Contain(metadata.Title));
    }

    /// <summary>
    /// Tests CreateBookFromMetadata keeps categories/tags unchanged when ai feature is disabled (indirect via ImportBookFromAsinAsync).
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookFromAsinAsync_DoesNotGenerateCategoriesTags_WhenFeatureDisabled()
    {
        // Setup
        var asin = "ASIN-1";

        var metadata = new MetadataDTO
        {
            Title = "AsinBook".Unique(),
            Authors = ["Jane Doe"],
            Series = "Series".Unique(),

            // keep cover fields empty so DownloadCover returns null
        };

        var scraper = Substitute.For<IAmazonScraper>();
        scraper.ScrapeFromAsin(asin).Returns(metadata);

        this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(scraper);

        this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration).Returns(Task.FromResult(false));

        // Execute
        var result = await this.testee.ImportBookFromAsinAsync(asin);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.ImportedBooks, Has.Count.EqualTo(1));

        var bookId = result.ImportedBooks[0].Id;

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var book = await context.Books
                .AsNoTracking()
                .Include(x => x.Categories).ThenInclude(x => x.Category)
                .Include(x => x.Tags).ThenInclude(x => x.Tag)
                .FirstAsync(x => x.Id == bookId);

            Assert.Multiple(() =>
            {
                Assert.That(book.Categories, Is.Empty);
                Assert.That(book.Tags, Is.Empty);
            });
        }

        await this.aiManager.DidNotReceiveWithAnyArgs()
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(default!, default!);
    }

    /// <summary>
    /// Tests CreateBookFromMetadata overwrites categories/tags when ai feature is enabled (indirect via ImportBookFromAsinAsync).
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookFromAsinAsync_GeneratesCategoriesTags_WhenFeatureEnabled()
    {
        // Setup
        var asin = "ASIN-2";

        var metadata = new MetadataDTO
        {
            Title = "AsinBook".Unique(),
            Authors = ["Jane Doe"],
            Series = "Series".Unique(),
        };

        var scraper = Substitute.For<IAmazonScraper>();
        scraper.ScrapeFromAsin(asin).Returns(metadata);

        this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon).Returns(scraper);

        this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration).Returns(Task.FromResult(true));

        this.categoriesLogic.GetCategoriesAsync(1, 100, CategorySortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<CategoryDTO>
            {
                Items = [new CategoryDTO { Name = "LibraryCat".Unique() }],
                TotalCount = 1,
            }));

        this.tagsLogic.GetTagsAsync(1, 100, TagSortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<TagDTO>
            {
                Items = [new TagDTO { Name = "LibraryTag".Unique() }],
                TotalCount = 1,
            }));

        var genCats = new List<string> { "GenCat1".Unique() };
        var genTags = new List<string> { "GenTag1".Unique(), "GenTag2".Unique() };

        this.aiManager.GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(
                Arg.Any<string>(),
                Arg.Any<string>())
            .Returns(Task.FromResult<AiGenerateCategoriesTagsResultDTO?>(new AiGenerateCategoriesTagsResultDTO
            {
                Categories = genCats,
                Tags = genTags,
            }));

        // Execute
        var result = await this.testee.ImportBookFromAsinAsync(asin);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.ImportedBooks, Has.Count.EqualTo(1));

        var bookId = result.ImportedBooks[0].Id;

        await using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var book = await context.Books
                .AsNoTracking()
                .Include(x => x.Categories).ThenInclude(x => x.Category)
                .Include(x => x.Tags).ThenInclude(x => x.Tag)
                .FirstAsync(x => x.Id == bookId);

            var cats = book.Categories.Select(x => x.Category.Name).ToList();
            var tags = book.Tags.Select(x => x.Tag.Name).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(cats, Is.EquivalentTo(genCats));
                Assert.That(tags, Is.EquivalentTo(genTags));
            });
        }

        _ = this.aiManager.Received(1)
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(Arg.Any<string>(), Arg.Any<string>());
    }

    /// <summary>
    /// Tests DeleteFiles deletes the directory.
    /// </summary>
    [Test]
    public void DeleteFiles_DeletesDirectory()
    {
        // Setup
        var id = Guid.NewGuid();

        // Execute
        this.testee.DeleteFiles(id);

        // Assert
        this.bookStorage.Received(1).DeleteDirectory(id);
    }

    /// <summary>
    /// Tests BookFileExists returns true when a file with the same SHA256 exists.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BookFileExists_ReturnsTrue_WhenFileWithSameChecksumExists()
    {
        // Setup
        var file = BookParserHelper.CoverBytes.ToFile("TestFile");

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var location = new LocationModel
            {
                FileInfo = this.mapper.FileInfoDtoToFileInfoModel(file.ToFileInfo("TestFile")),
            };
            var book = new BookModel
            {
                Title = "TestBook".Unique(),
                Description = "Description",
                Location = location,
            };
            var series = new SeriesModel
            {
                Name = "TestSeries".Unique(),
                Books = [book],
            };
            context.Series.Add(series);
            context.SaveChanges();
        }

        // Execute
        var result = await this.testee.BookFileExists(file);

        // Assert
        Assert.That(result, Is.True);
    }

    /// <summary>
    /// Tests BookFileExists returns false when file checksum does not exist.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BookFileExists_ReturnsFalse_WhenFileWithChecksumDoesNotExist()
    {
        // Setup
        var file = BookParserHelper.RedDotBytes.ToFile("TestFile2");

        // Execute
        var result = await this.testee.BookFileExists(file);

        // Assert
        Assert.That(result, Is.False);
    }

    /// <summary>
    /// Tests BookFileExists throws ArgumentNullException when file is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task BookFileExists_ThrowsArgumentNullException_WhenFileIsNull()
    {
        // Execute and Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        {
            await this.testee.BookFileExists(null!);
        });
    }

    /// <summary>
    /// Tests that CreateBookAsync saves the authors in order, each only once and without empty ones.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateBookAsync_SavesAuthorsInOrder()
    {
        // Setup
        var suffix = "Order".Unique();
        var createDto = new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Authors =
            [
                new CreateAuthorDTO { FirstName = "Zoe", LastName = suffix },
                new CreateAuthorDTO { FirstName = "Adam", LastName = suffix },
                new CreateAuthorDTO { FirstName = string.Empty, LastName = " " },
                new CreateAuthorDTO { FirstName = "Zoe", LastName = suffix },
                new CreateAuthorDTO { FirstName = string.Empty, LastName = $"Adam {suffix}" },
                new CreateAuthorDTO { FirstName = "Mia", LastName = suffix },
            ],
        };

        // Execute
        var result = await this.testee.CreateBookAsync(createDto);

        // Assert
        var saved = await this.testee.GetBookByIdAsync(result!.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.Authors.Select(x => x.FirstName), Is.EqualTo(["Zoe", "Adam", "Mia"]));
            Assert.That(saved!.Authors.Select(x => x.FirstName), Is.EqualTo(["Zoe", "Adam", "Mia"]));
        });
    }

    /// <summary>
    /// Tests that UpdateBookAsync can add, remove and reorder authors.
    /// </summary>
    /// <param name="updated">The updated authors.</param>
    /// <returns>A task.</returns>
    [TestCase("C,A,B")]
    [TestCase("B")]
    [TestCase("D,B,A,E,C")]
    [TestCase("D")]
    [TestCase("A,B,C")]
    [TestCase("")]
    public async Task UpdateBookAsync_UpdatesAuthors(string updated)
    {
        ArgumentNullException.ThrowIfNull(updated);

        // Setup
        var suffix = "Update".Unique();
        var expected = updated.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var book = await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Authors = "A,B,C".Split(',').Select(x => new CreateAuthorDTO { FirstName = x, LastName = suffix }).ToList(),
        });

        // Execute
        book!.Authors = expected.Select(x => new AuthorDTO { FirstName = x, LastName = suffix }).ToList();
        var result = await this.testee.UpdateBookAsync(book.Id, book);

        // Assert
        var saved = await this.testee.GetBookByIdAsync(book.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Authors.Select(x => x.FirstName), Is.EqualTo(expected));
            Assert.That(saved!.Authors.Select(x => x.FirstName), Is.EqualTo(expected));
        });

        // authors without any books are cleaned up, all others are kept
        using var context = new KapitelShelfDBContext(this.dbOptions);
        Assert.That(context.Authors.Where(x => x.LastName == suffix).Select(x => x.FirstName), Is.EquivalentTo(expected));
    }

    /// <summary>
    /// Tests that a book is found once by each of its authors.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Search_FindsBookOnce_ByAnyAuthor()
    {
        // Setup
        var names = new[] { Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N") };
        var book = await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = "Anthology".Unique(),
            Description = "Description",
            Authors = names.Select(x => new CreateAuthorDTO { FirstName = "Writer", LastName = x }).ToList(),
            Categories = [new CreateCategoryDTO { Name = "C1".Unique() }, new CreateCategoryDTO { Name = "C2".Unique() }],
            Tags = [new CreateTagDTO { Name = "T1".Unique() }, new CreateTagDTO { Name = "T2".Unique() }],
        });

        foreach (var name in names)
        {
            // Execute
            var search = await this.testee.Search(name, 1, 100);
            var filter = await this.testee.GetBooksAsync(1, 100, BookSortByDTO.Default, SortDirectionDTO.Asc, name);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(search.Items.Count(x => x.Id == book!.Id), Is.EqualTo(1));
                Assert.That(search.Items.First().Id, Is.EqualTo(book!.Id));
                Assert.That(search.Items.First().Authors.Select(x => x.LastName), Is.EqualTo(names));
                Assert.That(search.TotalCount, Is.EqualTo(search.Items.Count));
                Assert.That(filter.Items.Count(x => x.Id == book.Id), Is.EqualTo(1));
            });
        }
    }

    /// <summary>
    /// Tests that sorting by author only uses the main author.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBooksAsync_SortsByMainAuthor()
    {
        // Setup
        var token = Guid.NewGuid().ToString("N");
        async Task Create(string title, params string[] authors) => await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = $"{title} {token}",
            Description = "Description",
            Authors = authors.Select(x => new CreateAuthorDTO { FirstName = x, LastName = token }).ToList(),
        });

        await Create("1", "Mia", "Zoe");
        await Create("2", "Zoe", "Adam");
        await Create("3", "Adam", "Zoe", "Mia");

        // the same main author as the first book, so the co-author must not influence the order
        await Create("4", "Mia", "Adam");

        // Execute
        var asc = await this.testee.GetBooksAsync(1, 100, BookSortByDTO.Author, SortDirectionDTO.Asc, null);
        var desc = await this.testee.GetBooksAsync(1, 100, BookSortByDTO.Author, SortDirectionDTO.Desc, null);

        // Assert
        IEnumerable<string> Titles(PagedResult<BookDTO> result) => result.Items.Where(x => x.Title.EndsWith(token, StringComparison.Ordinal)).Select(x => x.Title[..1]);
        Assert.Multiple(() =>
        {
            Assert.That(Titles(asc), Is.EqualTo(["3", "1", "4", "2"]));
            Assert.That(Titles(desc), Is.EqualTo(["2", "4", "1", "3"]));
        });
    }

    /// <summary>
    /// Tests that CleanupDatabase keeps authors, that are only a co-author.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CleanupDatabase_KeepsCoAuthors()
    {
        // Setup
        var suffix = "Cleanup".Unique();
        await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = "Book".Unique(),
            Description = "Description",
            Authors =
            [
                new CreateAuthorDTO { FirstName = "Main", LastName = suffix },
                new CreateAuthorDTO { FirstName = "Co", LastName = suffix },
            ],
        });

        using var context = new KapitelShelfDBContext(this.dbOptions);
        context.Authors.Add(new AuthorModel { FirstName = "Orphan", LastName = suffix });
        await context.SaveChangesAsync();

        // Execute
        await this.testee.CleanupDatabase();

        // Assert
        Assert.That(context.Authors.Where(x => x.LastName == suffix).Select(x => x.FirstName), Is.EquivalentTo(["Main", "Co"]));
    }

    /// <summary>
    /// Tests CleanupDatabase keeps failed cloud imports and their files.
    /// </summary>
    /// <param name="isIgnored">Whether the failed import is ignored.</param>
    /// <returns>A task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task CleanupDatabase_KeepsFailedCloudImports(bool isIgnored)
    {
        // Setup
        var filePath = "failed.epub".Unique();
        var failedImport = new FailedCloudFileImportModel
        {
            Storage = new CloudStorageModel
            {
                CloudOwnerEmail = "owner".Unique(),
                CloudOwnerName = "owner",
                RCloneConfig = "rclone.conf",
            },
            FileInfo = new FileInfoModel
            {
                FilePath = filePath,
                MimeType = "mimetype",
                Sha256 = "hash".Unique(),
            },
            ErrorMessaget = "error",
            FailedAt = DateTime.UtcNow,
            IsIgnored = isIgnored,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.FailedCloudFileImports.Add(failedImport);
            await context.SaveChangesAsync();
        }

        // Execute
        await this.testee.CleanupDatabase();

        // Assert
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(await context.FailedCloudFileImports.AnyAsync(x => x.Id == failedImport.Id), Is.True);
            this.bookStorage.DidNotReceive().DeleteFile(filePath);
        }
    }

    /// <summary>
    /// Tests CleanupDatabase removes orphaned entries and deletes files.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CleanupDatabase_RemovesOrphans()
    {
        // Setup
        var authorId = Guid.NewGuid();
        var seriesId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var tagId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        var fileInfoId = Guid.NewGuid();

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Authors.Add(new AuthorModel
            {
                Id = authorId,
                FirstName = "Orphan".Unique(),
                LastName = "Author".Unique(),
            });
            context.Series.Add(new SeriesModel
            {
                Id = seriesId,
                Name = "OrphanSeries".Unique(),
            });
            context.Categories.Add(new CategoryModel
            {
                Id = categoryId,
                Name = "OrphanCategory".Unique(),
            });
            context.Tags.Add(new TagModel
            {
                Id = tagId,
                Name = "OrphanTag".Unique(),
            });
            context.Locations.Add(new LocationModel
            {
                Id = locationId,
                Type = LocationType.KapitelShelf,
            });
            context.FileInfos.Add(new FileInfoModel
            {
                Id = fileInfoId,
                FilePath = "orphan.file",
                MimeType = "mimetype",
                Sha256 = "hash",
            });
            context.SaveChanges();
        }

        // Execute
        await this.testee.CleanupDatabase();

        // Assert
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.Authors.FirstOrDefault(x => x.Id == authorId), Is.Null);
                Assert.That(context.Series.FirstOrDefault(x => x.Id == seriesId), Is.Null);
                Assert.That(context.Categories.FirstOrDefault(x => x.Id == categoryId), Is.Null);
                Assert.That(context.Tags.FirstOrDefault(x => x.Id == tagId), Is.Null);
                Assert.That(context.Locations.FirstOrDefault(x => x.Id == locationId), Is.Null);
                Assert.That(context.FileInfos.FirstOrDefault(x => x.Id == fileInfoId), Is.Null);
            });
        }
    }

    /// <summary>
    /// Tests AiGenerateCategoriesTags returns null when book does not exist.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AiGenerateCategoriesTags_ReturnsNull_WhenBookNotFound()
    {
        // Setup
        var bookId = Guid.NewGuid();

        // Execute
        var result = await this.testee.AiGenerateCategoriesTags(bookId);

        // Assert
        Assert.That(result, Is.Null);
        await this.aiManager.DidNotReceiveWithAnyArgs()
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(default!, default!);
    }

    /// <summary>
    /// Tests AiGenerateCategoriesTags returns ai result and calls dependencies.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AiGenerateCategoriesTags_ReturnsResult_WhenBookExists()
    {
        // Setup
        var createdBookDto = await this.testee.CreateBookAsync(new CreateBookDTO
        {
            Title = "AiBook".Unique(),
            Description = "Desc",
            Categories = [
                new CreateCategoryDTO
                {
                    Name = "ExistingCat".Unique(),
                },
            ],
            Tags = [
                new CreateTagDTO
                {
                    Name = "ExistingTag".Unique(),
                },
            ],
            Series = new CreateSeriesDTO
            {
                Name = "Series".Unique(),
            },
            Authors =
            [
                new CreateAuthorDTO
                {
                    FirstName = "A".Unique(),
                    LastName = "B".Unique(),
                },
            ],
        });
        Assert.That(createdBookDto, Is.Not.Null);

        this.categoriesLogic.GetCategoriesAsync(1, 100, CategorySortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<CategoryDTO>
            {
                Items = [new CategoryDTO { Name = "LibraryCat".Unique() }],
                TotalCount = 1,
            }));

        this.tagsLogic.GetTagsAsync(1, 100, TagSortByDTO.Default, SortDirectionDTO.Desc, null)
            .Returns(Task.FromResult(new PagedResult<TagDTO>
            {
                Items = [new TagDTO { Name = "LibraryTag".Unique() }],
                TotalCount = 1,
            }));

        var aiResult = new AiGenerateCategoriesTagsResultDTO
        {
            Categories = ["GenCat1".Unique(), "GenCat2".Unique()],
            Tags = ["GenTag1".Unique()],
        };

        this.aiManager.GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(
                Arg.Any<string>(),
                Arg.Any<string>())
            .Returns(Task.FromResult<AiGenerateCategoriesTagsResultDTO?>(aiResult));

        // Execute
        var result = await this.testee.AiGenerateCategoriesTags(createdBookDto.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Categories, Is.EquivalentTo(aiResult.Categories));
            Assert.That(result.Tags, Is.EquivalentTo(aiResult.Tags));
        });

        _ = this.categoriesLogic.Received(1)
            .GetCategoriesAsync(1, 100, CategorySortByDTO.Default, SortDirectionDTO.Desc, null);

        _ = this.tagsLogic.Received(1)
            .GetTagsAsync(1, 100, TagSortByDTO.Default, SortDirectionDTO.Desc, null);

        _ = this.aiManager.Received(1)
            .GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(Arg.Any<string>(), Arg.Any<string>());
    }

    /// <summary>
    /// Tests GetDuplicatesAsync ignores book with same id.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetDuplicatesAsync_IgnoresDuplicateWithSameId()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_Duplicate".Unique(),
        };

        var bookId = Guid.NewGuid();
        var title = "Duplicate_Book".Unique();

        var book = new BookModel
        {
            Id = bookId,
            Title = title,
            Description = "Description",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetBooksAsync(
            page: 1,
            pageSize: 10,
            sortBy: BookSortByDTO.Default,
            sortDir: SortDirectionDTO.Asc,
            filter: null);

        // Assert
        Assert.That(result.Items, Is.Not.Null);
    }

    /// <summary>
    /// Tests GetDuplicatesAsync finds duplicate with same title.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetDuplicatesAsync_FindsDuplicateWithSameTitle()
    {
        // Setup
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_FindDupByTitle".Unique(),
        };

        var title = "Duplicate_Title".Unique();
        var bookId1 = Guid.NewGuid();
        var bookId2 = Guid.NewGuid();

        var book1 = new BookModel
        {
            Id = bookId1,
            Title = title,
            Description = "Description 1",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        var book2 = new BookModel
        {
            Id = bookId2,
            Title = title,
            Description = "Description 2",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Add(series);
            context.Books.Add(book1);
            context.Books.Add(book2);
            await context.SaveChangesAsync();
        }

        // Execute - calling with book2 info should find book1 (but not book2 since same id)
        var result = await this.testee.GetBooksAsync(
            page: 1,
            pageSize: 100,
            sortBy: BookSortByDTO.Default,
            sortDir: SortDirectionDTO.Asc,
            filter: null);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.GreaterThanOrEqualTo(2));
            var book1Result = result.Items.FirstOrDefault(x => x.Id == bookId1);
            var book2Result = result.Items.FirstOrDefault(x => x.Id == bookId2);
            Assert.That(book1Result, Is.Not.Null);
            Assert.That(book2Result, Is.Not.Null);
        });
    }

    /// <summary>
    /// Tests that the file is added to an existing book without a file, which keeps its metadata.
    /// </summary>
    /// <param name="hasLocation">Whether the book has a location without a file.</param>
    /// <returns>A task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ImportBookAsync_AddsFile_ToBookWithoutFile(bool hasLocation)
    {
        // Setup
        var title = "Fileless".Unique();
        var bookId = await this.AddBook(title, ("Jane", "Doe"), hasLocation ? new LocationModel { Type = LocationType.KapitelShelf } : null);

        // Execute
        var result = await this.testee.ImportBookAsync(this.SetupImport(title, "new.epub", ("jane", "doe")));

        // Assert
        var books = await this.GetBooksByTitle(title);
        Assert.Multiple(() =>
        {
            Assert.That(result.Errors, Is.Empty);
            Assert.That(result.ImportedBooks.Single().Id, Is.EqualTo(bookId));
            Assert.That(books, Has.Count.EqualTo(1));
            Assert.That(books[0].Description, Is.EqualTo("Original"));
            Assert.That(books[0].Location!.Type, Is.EqualTo(LocationType.KapitelShelf));
            Assert.That(books[0].Location!.FileInfo!.FilePath, Is.EqualTo(Path.Combine(bookId.ToString(), "new.epub")));
        });
    }

    /// <summary>
    /// Tests that an existing file is only replaced when requested, also when the new file has the same name.
    /// </summary>
    /// <param name="fileName">The name of the new file.</param>
    /// <returns>A task.</returns>
    [TestCase("old.epub")]
    [TestCase("new.epub")]
    public async Task ImportBookAsync_ReplacesFile_OnlyWhenRequested(string fileName)
    {
        // Setup
        var title = "Replace".Unique();
        var bookId = Guid.NewGuid();
        var oldPath = Path.Combine(bookId.ToString(), "old.epub");
        await this.AddBook(title, ("Jane", "Doe"), CreateFileLocation(oldPath), bookId);
        var file = this.SetupImport(title, fileName, ("Jane", "Doe"));

        // Execute
        var kept = await this.testee.ImportBookAsync(file);
        var keptSha = (await this.GetBooksByTitle(title)).Single().Location!.FileInfo!.Sha256;
        var replaced = await this.testee.ImportBookAsync(file, duplicateHandling: DuplicateHandlingDTO.ReplaceFile);
        await this.testee.CleanupDatabase();

        // Assert
        var fileInfo = (await this.GetBooksByTitle(title)).Single().Location!.FileInfo!;
        Assert.Multiple(() =>
        {
            Assert.That(kept.Errors, Is.EqualTo([$"Already exists with a different file: \"{title}\""]));
            Assert.That(kept.ErrorReason, Is.EqualTo(ImportErrorReasonDTO.DifferentFile));
            Assert.That(keptSha, Is.EqualTo("old"));
            Assert.That(replaced.Errors, Is.Empty);
            Assert.That(fileInfo.Sha256, Is.EqualTo("new"));
            Assert.That(fileInfo.FilePath, Is.EqualTo(Path.Combine(bookId.ToString(), fileName)));
        });
        this.bookStorage.Received(fileName == "old.epub" ? 0 : 1).DeleteFile(oldPath);
        this.bookStorage.DidNotReceive().DeleteFile(fileInfo.FilePath == oldPath ? oldPath : fileInfo.FilePath);
    }

    /// <summary>
    /// Tests that a book stays linked to its cloud storage until it gets another file, also when that has the same name.
    /// </summary>
    /// <param name="newFileName">The name of the new file.</param>
    /// <returns>A task.</returns>
    [TestCase("old.epub")]
    [TestCase("new.epub")]
    public async Task UpdateBookAsync_KeepsCloudStorage_WhileFileIsUnchanged(string newFileName)
    {
        // Setup
        var title = "Cloud".Unique();
        var bookId = Guid.NewGuid();
        var location = CreateCloudLocation(Path.Combine(bookId.ToString(), "old.epub"));
        await this.AddBook(title, ("Jane", "Doe"), location, bookId);

        // Execute
        var book = await this.testee.GetBookByIdAsync(bookId);
        book!.Description = "Edited";
        book.Location!.CloudStorageId = Guid.NewGuid(); // is not trusted
        await this.testee.UpdateBookAsync(bookId, book);
        var edited = await this.testee.GetBookByIdAsync(bookId);

        book.Location.FileInfo!.FilePath = Path.Combine(bookId.ToString(), newFileName);
        book.Location.FileInfo.Sha256 = "new";
        await this.testee.UpdateBookAsync(bookId, book);
        var changed = await this.testee.GetBookByIdAsync(bookId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(edited!.Description, Is.EqualTo("Edited"));
            Assert.That(edited.Location!.CloudStorageId, Is.EqualTo(location.CloudStorage!.Id));
            Assert.That(edited.Location.CloudStorageType, Is.EqualTo(CloudTypeDTO.OneDrive));
            Assert.That(changed!.Location!.CloudStorageId, Is.Null);
            Assert.That(changed.Location.CloudStorageType, Is.Null);
            Assert.That(changed.Location.FileInfo!.Sha256, Is.EqualTo("new"));
        });
    }

    /// <summary>
    /// Tests that a replaced file is not linked to the cloud storage of the previous file.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_ClearsCloudStorage_WhenFileIsReplaced()
    {
        // Setup
        var title = "CloudReplace".Unique();
        var bookId = Guid.NewGuid();
        await this.AddBook(title, ("Jane", "Doe"), CreateCloudLocation(Path.Combine(bookId.ToString(), "old.epub")), bookId);

        // Execute
        await this.testee.ImportBookAsync(this.SetupImport(title, "new.epub", ("Jane", "Doe")), duplicateHandling: DuplicateHandlingDTO.ReplaceFile);

        // Assert
        var location = (await this.GetBooksByTitle(title)).Single().Location!;
        Assert.Multiple(() =>
        {
            Assert.That(location.FileInfo!.Sha256, Is.EqualTo("new"));
            Assert.That(location.CloudStorageId, Is.Null);
        });
    }

    /// <summary>
    /// Tests that a replaced file updates the page number, unless it was set by the user.
    /// </summary>
    /// <param name="pageNumber">The existing page number.</param>
    /// <param name="isEstimated">Whether the existing page number is estimated.</param>
    /// <param name="newPageNumber">The page number of the new file.</param>
    /// <param name="expected">The expected page number.</param>
    /// <returns>A task.</returns>
    [TestCase(null, false, 200, 200)]
    [TestCase(100, true, 200, 200)]
    [TestCase(100, true, null, 100)]
    [TestCase(100, false, 200, 100)]
    public async Task ImportBookAsync_UpdatesPageNumber_WhenFileIsReplaced(int? pageNumber, bool isEstimated, int? newPageNumber, int expected)
    {
        // Setup
        var title = "PageReplace".Unique();
        var bookId = await this.AddBook(title, null, null);
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var existing = await context.Books.SingleAsync(x => x.Id == bookId);
            existing.PageNumber = pageNumber;
            existing.IsPageNumberEstimated = isEstimated;
            await context.SaveChangesAsync();
        }

        var file = this.SetupImport(title, "new.epub");
        var parsingResult = await this.bookParserManager.Parse(file);
        parsingResult.Book.PageNumber = newPageNumber;
        parsingResult.Book.IsPageNumberEstimated = newPageNumber is not null;

        // Execute
        await this.testee.ImportBookAsync(file, duplicateHandling: DuplicateHandlingDTO.ReplaceFile);

        // Assert
        var book = (await this.GetBooksByTitle(title)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(book.PageNumber, Is.EqualTo(expected));
            Assert.That(book.IsPageNumberEstimated, Is.EqualTo(isEstimated || pageNumber is null));
        });
    }

    /// <summary>
    /// Tests that books with another location type are never changed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_KeepsBooksWithOtherLocation()
    {
        // Setup
        var title = "Kindle".Unique();
        await this.AddBook(title, null, new LocationModel { Type = LocationType.Kindle });

        // Execute
        var result = await this.testee.ImportBookAsync(this.SetupImport(title, "new.epub"), duplicateHandling: DuplicateHandlingDTO.ReplaceFile);

        // Assert
        var book = (await this.GetBooksByTitle(title)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.Errors, Has.Count.EqualTo(1));
            Assert.That(result.ErrorReason, Is.EqualTo(ImportErrorReasonDTO.OtherLocation));
            Assert.That(book.Location!.Type, Is.EqualTo(LocationType.Kindle));
            Assert.That(book.Location!.FileInfo, Is.Null);
        });
    }

    /// <summary>
    /// Tests that a duplicate can be imported as a new book, and that both books can still be edited.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_CreatesNewBook_WhenRequested()
    {
        // Setup
        var title = "New".Unique();
        var existingId = await this.AddBook(title, null, CreateFileLocation($"{title}.epub"));

        // Execute
        var result = await this.testee.ImportBookAsync(this.SetupImport(title, "new.epub"), duplicateHandling: DuplicateHandlingDTO.CreateNew);

        // Assert
        var books = await this.GetBooksByTitle(title);
        Assert.Multiple(() =>
        {
            Assert.That(result.Errors, Is.Empty);
            Assert.That(books, Has.Count.EqualTo(2));
        });

        var existing = await this.testee.GetBookByIdAsync(existingId);
        existing!.Description = "Edited";
        var edited = await this.testee.UpdateBookAsync(existingId, existing);
        Assert.That(edited!.Description, Is.EqualTo("Edited"));

        // it is not clear anymore to which book another file belongs
        var third = await this.testee.ImportBookAsync(this.SetupImport(title, "third.epub"), duplicateHandling: DuplicateHandlingDTO.ReplaceFile);
        Assert.Multiple(() =>
        {
            Assert.That(third.Errors, Is.EqualTo([$"Already exists multiple times: \"{title}\""]));
            Assert.That(third.ErrorReason, Is.EqualTo(ImportErrorReasonDTO.MultipleBooks));
        });
    }

    /// <summary>
    /// Tests that a file with an existing title but another author is only imported when requested.
    /// </summary>
    /// <param name="hasFile">Whether the existing book has a file.</param>
    /// <returns>A task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ImportBookAsync_ReturnsError_ForOtherAuthor(bool hasFile)
    {
        // Setup
        var title = "SameTitle".Unique();
        await this.AddBook(title, ("Jane", "Doe"), hasFile ? CreateFileLocation($"{title}.epub") : null);
        var file = this.SetupImport(title.ToUpperInvariant(), "new.epub", ("John", "Smith"));

        // Execute
        var result = await this.testee.ImportBookAsync(file);
        var kept = await this.GetBooksByTitle(title);
        var replaced = await this.testee.ImportBookAsync(file, duplicateHandling: DuplicateHandlingDTO.ReplaceFile);

        // Assert
        var book = (await this.GetBooksByTitle(title)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(
                result.Errors,
                Is.EqualTo([$"Already exists with a different author: \"{title.ToUpperInvariant()}\" (existing book: Jane Doe; file: John Smith)"]));
            Assert.That(result.ErrorReason, Is.EqualTo(ImportErrorReasonDTO.DifferentFile));
            Assert.That(kept.Single().Location?.FileInfo?.Sha256, Is.EqualTo(hasFile ? "old" : null));
            Assert.That(replaced.Errors, Is.Empty);
            Assert.That(book.Location!.FileInfo!.Sha256, Is.EqualTo("new"));
        });
    }

    /// <summary>
    /// Tests that a title can only be used once, also with another author, but the authors of existing duplicates can be changed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateAndUpdateBookAsync_ThrowOnSameTitle_ForOtherAuthor()
    {
        // Setup
        var title = "OnlyOnce".Unique();
        await this.AddBook(title, ("Jane", "Doe"), null);
        var duplicateId = await this.AddBook(title, ("John", "Smith"), null);
        var otherId = await this.AddBook("Other".Unique(), ("John", "Smith"), null);

        // Execute
        var duplicate = await this.testee.GetBookByIdAsync(duplicateId);
        duplicate!.Authors = [new AuthorDTO { FirstName = "Jane", LastName = "Doe" }];
        var updated = await this.testee.UpdateBookAsync(duplicateId, duplicate);

        var other = await this.testee.GetBookByIdAsync(otherId);
        other!.Title = title;
        var updateError = await Assert.ThrowsAsync<InvalidOperationException>(() => this.testee.UpdateBookAsync(otherId, other));
        var createError = await Assert.ThrowsAsync<DuplicateBookException>(() => this.testee.CreateBookAsync(new CreateBookDTO { Title = title }));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(updated!.Authors.Single().LastName, Is.EqualTo("Doe"));
            Assert.That(updateError!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
            Assert.That(createError!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
        });
    }

    /// <summary>
    /// Tests that the file name is used, when the file has no title.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_UsesFileName_WithoutTitle()
    {
        // Setup
        var name = "FileName".Unique();

        // Execute
        var result = await this.testee.ImportBookAsync(this.SetupImport(" ", $"{name}.epub"));

        // Assert
        Assert.That(result.ImportedBooks.Single().Title, Is.EqualTo(name));
    }

    /// <summary>
    /// Tests that no book is left behind, when its file could not be saved.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ImportBookAsync_DeletesBook_WhenFileCannotBeSaved()
    {
        // Setup
        var title = "Broken".Unique();
        var file = this.SetupImport(title, "new.epub");
        this.bookStorage.Save(Arg.Any<Guid>(), file).Returns(Task.FromException<FileInfoDTO>(new IOException("disk full")));

        // Execute
        var ex = await Assert.ThrowsAsync<IOException>(() => this.testee.ImportBookAsync(file));

        // Assert
        var books = await this.GetBooksByTitle(title);
        Assert.Multiple(() =>
        {
            Assert.That(ex!.Message, Is.EqualTo("disk full"));
            Assert.That(books, Is.Empty);
        });
    }

    private static LocationModel CreateFileLocation(string path) => new()
    {
        Type = LocationType.KapitelShelf,
        FileInfo = new FileInfoModel { FilePath = path, FileSizeBytes = 1, MimeType = "application/epub+zip", Sha256 = "old" },
    };

    private static LocationModel CreateCloudLocation(string path)
    {
        var location = CreateFileLocation(path);
        location.CloudStorage = new CloudStorageModel
        {
            CloudOwnerEmail = "owner".Unique(),
            CloudOwnerName = "owner",
            RCloneConfig = "rclone.conf",
        };
        return location;
    }

    /// <summary>
    /// Helper for building a parsing result for test.
    /// </summary>
    private static BookParsingResult CreateParsingResult(string title, string? description = null, List<string>? categories = null, List<string>? tags = null)
    {
        return new BookParsingResult
        {
            Book = new BookDTO
            {
                Title = title,
                Description = description ?? string.Empty,
                Series = new SeriesDTO
                {
                    Name = "TestSeries".Unique(),
                },
                Categories = categories?.Select(x => new CategoryDTO { Name = x }).ToList() ?? [
                    new CategoryDTO
                    {
                        Name = "TestCategory".Unique(),
                    },
                ],
                Tags = tags?.Select(x => new TagDTO { Name = x }).ToList() ?? [
                    new TagDTO
                    {
                        Name = "TestTag".Unique(),
                    },
                ],
            },
        };
    }

    private IFormFile SetupImport(string title, string fileName, (string First, string Last)? author = null)
    {
        var file = Substitute.For<IFormFile>();
        file.FileName.Returns(fileName);

        var parsingResult = CreateParsingResult(title);
        if (author is not null)
        {
            parsingResult.Book.Authors = [new AuthorDTO { FirstName = author.Value.First, LastName = author.Value.Last }];
        }

        this.bookParserManager.IsBulkFile(file).Returns(false);
        this.bookParserManager.Parse(file).Returns(Task.FromResult(parsingResult));
        this.bookStorage.Save(Arg.Any<Guid>(), file).Returns(x => Task.FromResult(new FileInfoDTO
        {
            FilePath = Path.Combine(x.Arg<Guid>().ToString(), fileName),
            FileSizeBytes = 2,
            MimeType = "application/epub+zip",
            Sha256 = "new",
        }));

        return file;
    }

    private async Task<Guid> AddBook(string title, (string First, string Last)? author, LocationModel? location, Guid? id = null)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);

        var book = new BookModel
        {
            Id = id ?? Guid.NewGuid(),
            Title = title,
            Description = "Original",
            Series = new SeriesModel { Name = "Series".Unique() },
            Location = location,
        };
        if (author is not null)
        {
            var (first, last) = author.Value;
            var model = await context.Authors.FirstOrDefaultAsync(x => x.FirstName == first && x.LastName == last)
                ?? new AuthorModel { FirstName = first, LastName = last };
            book.Authors.Add(new BookAuthorModel { Author = model });
        }

        context.Books.Add(book);
        await context.SaveChangesAsync();
        return book.Id;
    }

    private async Task<List<BookModel>> GetBooksByTitle(string title)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);
        return await context.Books
            .AsNoTracking()
            .Include(x => x.Location)
                .ThenInclude(x => x!.FileInfo)
            .Where(x => x.Title == title)
            .ToListAsync();
    }
}
