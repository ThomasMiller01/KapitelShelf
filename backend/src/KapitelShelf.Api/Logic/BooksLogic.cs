// <copyright file="BooksLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using System.Linq.Expressions;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Ai;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.BookParser;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Reader;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Extensions.Query;
using KapitelShelf.Api.Logic.Exceptions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.MetadataScraper;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="BooksLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="mapper">The mapper.</param>
/// <param name="bookParserManager">The book parser manager.</param>
/// <param name="bookStorage">The book storage.</param>
/// <param name="metadataScraperManager">The metadata scraper manager.</param>
/// <param name="notifications">The notifications logic.</param>
/// <param name="aiManager">The ai manager.</param>
/// <param name="categoriesLogic">The categories logic.</param>
/// <param name="tagsLogic">The tags logic.</param>
public class BooksLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    Mapper mapper,
    IBookParserManager bookParserManager,
    IBookStorage bookStorage,
    IMetadataScraperManager metadataScraperManager,
    INotificationsLogic notifications,
    IAiManager aiManager,
    ICategoriesLogic categoriesLogic,
    ITagsLogic tagsLogic) : IBooksLogic
{
    private const int MaxShownTextLength = 100;
    private const string BookSavepoint = "book";

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly Mapper mapper = mapper;

    private readonly IBookParserManager bookParserManager = bookParserManager;

    private readonly IBookStorage bookStorage = bookStorage;

    private readonly IMetadataScraperManager metadataScraperManager = metadataScraperManager;

    private readonly INotificationsLogic notifications = notifications;

    private readonly IAiManager aiManager = aiManager;

    private readonly ICategoriesLogic categoriesLogic = categoriesLogic;

    private readonly ITagsLogic tagsLogic = tagsLogic;

    /// <inheritdoc/>
    [Obsolete("Use GetBooksAsync() instead", false)]
    public async Task<IList<BookDTO>> GetBooksAsyncDeprecated()
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Books
            .AsNoTracking()

            .Include(x => x.Series)
            .Include(x => x.Authors)
                .ThenInclude(x => x.Author)
            .Include(x => x.Categories)
                .ThenInclude(x => x.Category)
            .Include(x => x.Tags)
                .ThenInclude(x => x.Tag)
            .Include(x => x.Cover)
            .Include(x => x.Location)
#nullable disable
                .ThenInclude(x => x.FileInfo)
#nullable restore
            .AsSingleQuery()

            .Select(x => this.mapper.BookModelToBookDto(x))
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<PagedResult<BookDTO>> GetBooksAsync(int page, int pageSize, BookSortByDTO sortBy, SortDirectionDTO sortDir, string? filter, Guid? libraryUserId = null, IReadOnlyCollection<MissingMetadataDTO>? missing = null, BookMetadataFilterDTO? metadata = null)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();
        context.ChangeTracker.LazyLoadingEnabled = false;

        var query = context.BookSearchView
            .AsNoTracking()
#pragma warning disable CS8602 // Dereference of a possibly null reference.
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Authors)
                    .ThenInclude(x => x.Author)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Series)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Cover)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Location)
             .Include(x => x.BookModel)
                .ThenInclude(x => x.Categories)
                    .ThenInclude(x => x.Category)
             .Include(x => x.BookModel)
                .ThenInclude(x => x.Tags)
                    .ThenInclude(x => x.Tag)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.UserMetadata)
                    .ThenInclude(x => x.User)
#pragma warning restore CS8602 // Dereference of a possibly null reference.
            .AsSingleQuery()

            .InLibrary(libraryUserId)
            .FilterByMissingMetadata(missing)
            .FilterByMetadata(metadata)
            .FilterBySearchtermQuery(filter)
            .SortBySearchtermQuery(filter);

        // apply sorting, if no filter is specified
        // or if a specific sorting is requested
        if (filter is null || sortBy != BookSortByDTO.Default)
        {
            query = query.ApplySorting(sortBy, sortDir);
        }

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)

            .Select(x => this.mapper.BookModelToBookDtoNullable(x.BookModel))
            .ToListAsync();

        var totalCount = await query.CountAsync();

        return new PagedResult<BookDTO>
        {
            Items = items
                .Where(x => x is not null)
                .Select(x => x!)
                .ToList(),
            TotalCount = totalCount,
        };
    }

    /// <inheritdoc/>
    public async Task<BookDTO?> GetBookByIdAsync(Guid bookId, Guid? userId = null)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var book = await context.Books
            .AsNoTracking()

            .Include(x => x.Authors)
                .ThenInclude(x => x.Author)
            .Include(x => x.Series)
            .Include(x => x.Cover)
            .Include(x => x.Location)
#pragma warning disable CS8602 // Dereference of a possibly null reference.
                .ThenInclude(x => x.FileInfo)
            .Include(x => x.Location)
                .ThenInclude(x => x.CloudStorage)
#pragma warning restore CS8602 // Dereference of a possibly null reference.
            .Include(x => x.Categories)
                .ThenInclude(x => x.Category)
            .Include(x => x.Tags)
                .ThenInclude(x => x.Tag)
            .Include(x => x.UserMetadata)
                .ThenInclude(x => x.User)
            .AsSingleQuery()

            .Where(x => x.Id == bookId)

            .Select(x => this.mapper.BookModelToBookDto(x))
            .FirstOrDefaultAsync();

        if (book is not null)
        {
            book.UserMetadata = book.UserMetadata
                .OrderByDescending(x => x.UserId == userId ? 1 : -1)
                .ToList();

            book.Libraries = await context.LibrarySeries
                .AsNoTracking()
                .Where(x => x.Series.Books.Any(b => b.Id == bookId))
                .OrderBy(x => x.User.Username)
                .Select(x => this.mapper.UserModelToUserDto(x.User))
                .ToListAsync();
        }

        // mark book as visited for user
        await this.MarkBookAsVisited(bookId, userId);

        return book;
    }

    /// <inheritdoc/>
    public async Task<PagedResult<BookDTO>> Search(string searchterm, int page, int pageSize, Guid? libraryUserId = null)
    {
        if (string.IsNullOrWhiteSpace(searchterm))
        {
            return new PagedResult<BookDTO> { Items = [], TotalCount = 0 };
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();
        context.ChangeTracker.LazyLoadingEnabled = false;

        var query = context.BookSearchView
            .AsNoTracking()

#pragma warning disable CS8602 // Dereference of a possibly null reference.
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Cover)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Authors)
                    .ThenInclude(x => x.Author)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Series)
            .Include(x => x.BookModel)
                .ThenInclude(x => x.Location)
#pragma warning restore CS8602 // Dereference of a possibly null reference.

            .InLibrary(libraryUserId)
            .FilterBySearchtermQuery(searchterm);

        var items = await query
            .SortBySearchtermQuery(searchterm)

            .Skip((page - 1) * pageSize)
            .Take(pageSize)

            .Select(x => this.mapper.BookModelToBookDtoNullable(x.BookModel))
            .ToListAsync();

        var totalCount = await query.CountAsync();

        return new PagedResult<BookDTO>
        {
            Items = items
                .Where(x => x is not null)
                .Select(x => x!)
                .ToList(),
            TotalCount = totalCount,
        };
    }

    /// <inheritdoc/>
    public async Task<BookDTO?> CreateBookAsync(CreateBookDTO createBookDTO, bool allowDuplicate = false, Guid? userId = null)
    {
        if (createBookDTO is null)
        {
            return null;
        }

        // check for duplicate books
        if (!allowDuplicate)
        {
            var newBook = this.mapper.CreateBookDtoToBookDto(createBookDTO);
            var duplicates = await this.GetDuplicatesAsync(newBook);
            if (duplicates.Count > 0)
            {
                throw new DuplicateBookException(
                    duplicates.Select(this.mapper.BookModelToBookDto).ToList(),
                    this.mapper.BookModelToBookDtoNullable(FindMatch(newBook, duplicates)));
            }
        }

        if (createBookDTO.Series is null)
        {
            // create new series based on book title
            createBookDTO.Series = new CreateSeriesDTO
            {
                Name = createBookDTO.Title,
            };
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();

        // check for existing series
        var series = await context.Series
            .Where(x => x.Name == createBookDTO.Series.Name)
            .FirstOrDefaultAsync();

        if (series is null)
        {
            // create new series
            series = this.mapper.CreateSeriesDtoToSeriesModel(createBookDTO.Series);
            context.Series.Add(series);
        }
        else
        {
            // update series.UpdatedAt
            series.UpdatedAt = DateTime.UtcNow;
        }

        // get existing authors or create new ones
        var authors = await GetOrCreateAuthorsAsync(context, createBookDTO.Authors.Select(x => (x.FirstName, x.LastName)));

        // save now, because of book foreign key constraints
        await context.SaveChangesAsync();

        var book = this.mapper.CreateBookDtoToBookModel(createBookDTO);
        book.Id = Guid.NewGuid();
        book.Series = series;

        // clear authors, categories and tags, as they will be added again
        book.Authors.Clear();
        book.Categories.Clear();
        book.Tags.Clear();

        SetAuthors(book, authors);

        // map categories and check for existing categories
        foreach (var category in createBookDTO.Categories)
        {
            var categoryModel = await context.Categories
                .Where(x => x.Name == category.Name)
                .FirstOrDefaultAsync();

            if (categoryModel is null)
            {
                categoryModel = this.mapper.CreateCategoryDtoToCategoryModel(category);
                categoryModel.Id = Guid.NewGuid();

                context.Categories.Add(categoryModel);
            }

            book.Categories.Add(new BookCategoryModel
            {
                BookId = book.Id,
                CategoryId = categoryModel.Id,
            });
        }

        // map tags and check for existing tags
        foreach (var tag in createBookDTO.Tags)
        {
            var tagModel = await context.Tags
                .Where(x => x.Name == tag.Name)
                .FirstOrDefaultAsync();

            if (tagModel is null)
            {
                tagModel = this.mapper.CreateTagDtoToTagModel(tag);
                tagModel.Id = Guid.NewGuid();

                context.Tags.Add(tagModel);
            }

            book.Tags.Add(new BookTagModel
            {
                BookId = book.Id,
                TagId = tagModel.Id,
            });
        }

        context.Books.Add(book);
        await context.SaveChangesAsync();

        if (userId is not null)
        {
            await context.AddSeriesToLibraryAsync(series.Id, userId.Value);
        }

        await transaction.CommitAsync();

        return this.mapper.BookModelToBookDto(book);
    }

    /// <inheritdoc/>
    public async Task<BookDTO?> UpdateBookAsync(Guid bookId, BookDTO bookDto)
    {
        if (bookDto is null)
        {
            return null;
        }

        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        var book = await context.Books
            .Include(b => b.Authors)
                .ThenInclude(x => x.Author)
            .Include(b => b.Series)
            .Include(b => b.Cover)
            .Include(b => b.Location)!
#pragma warning disable CS8602 // Dereference of a possibly null reference.
                .ThenInclude(l => l.FileInfo)
#pragma warning restore CS8602 // Dereference of a possibly null reference.
            .Include(b => b.Categories)
                .ThenInclude(bc => bc.Category)
            .Include(b => b.Tags)
                .ThenInclude(bt => bt.Tag)
            .AsSingleQuery()
            .FirstOrDefaultAsync(b => b.Id == bookId);

        if (book is null)
        {
            return null;
        }

        // check for other duplicate books, but still allow to edit books that are intentionally duplicated
        var identityChanged = book.Title != bookDto.Title
            || book.Location?.Url != bookDto.Location?.Url;
        if (identityChanged)
        {
            var duplicates = await this.GetDuplicatesAsync(bookDto);
            if (duplicates.Any(x => x.Id != bookId))
            {
                throw new InvalidOperationException(StaticConstants.DuplicateExceptionKey);
            }
        }

        // a changed page number was set by the user, so it isn't an estimate anymore
        var isPageNumberEstimated = bookDto.IsPageNumberEstimated
            && book.IsPageNumberEstimated
            && bookDto.PageNumber == book.PageNumber;

        // patch book root scalars
        context.Entry(book).CurrentValues.SetValues(new
        {
            bookDto.Title,
            bookDto.Description,
            bookDto.PageNumber,
            IsPageNumberEstimated = isPageNumberEstimated,
            bookDto.ReleaseDate,
            bookDto.SeriesNumber,
            UpdatedAt = DateTime.UtcNow,
        });

        // upsert Authors (M:N)
        SetAuthors(book, await GetOrCreateAuthorsAsync(context, bookDto.Authors.Select(x => (x.FirstName, x.LastName))));

        // upsert Series (N:1)
        Guid previousSeriesId;
        if (bookDto.Series is null)
        {
            throw new ArgumentNullException(nameof(bookDto.Series), "Series cannot be null when updating a book.");
        }
        else
        {
            var series = await context.Series
                   .SingleOrDefaultAsync(x => x.Name == bookDto.Series.Name)
                    ?? new SeriesModel
                    {
                        Name = bookDto.Series.Name,
                    };

            previousSeriesId = book.SeriesId;
            book.Series = series;
        }

        // upsert Cover (1:1)
        if (bookDto.Cover is null)
        {
            book.Cover = null;
        }
        else
        {
            var cover = await context.FileInfos
                   .SingleOrDefaultAsync(x => x.FilePath == bookDto.Cover.FilePath)
                    ?? new FileInfoModel
                    {
                        FilePath = bookDto.Cover.FilePath,
                        FileSizeBytes = bookDto.Cover.FileSizeBytes,
                        MimeType = bookDto.Cover.MimeType,
                        Sha256 = bookDto.Cover.Sha256,
                    };

            book.Cover = cover;
        }

        // upsert Location (1:1)
        if (bookDto.Location is null)
        {
            book.Location = null;
        }
        else
        {
            // the file only stays linked to its cloud storage while it is unchanged
            var fileUnchanged = bookDto.Location.FileInfo is not null
                && book.Location?.FileInfo?.Sha256 == bookDto.Location.FileInfo.Sha256;

            book.Location = new LocationModel
            {
                CloudStorageId = fileUnchanged ? book.Location?.CloudStorageId : null,
                Type = this.mapper.LocationTypeDtoToLocationType(bookDto.Location.Type),
                Url = bookDto.Location.Url,
                FileInfo = bookDto.Location.FileInfo is null
                    ? null
                    : await context.FileInfos.SingleOrDefaultAsync(x => x.FilePath == bookDto.Location.FileInfo.FilePath)
                        ?? new FileInfoModel
                        {
                            FilePath = bookDto.Location.FileInfo.FilePath,
                            FileSizeBytes = bookDto.Location.FileInfo.FileSizeBytes,
                            MimeType = bookDto.Location.FileInfo.MimeType,
                            Sha256 = bookDto.Location.FileInfo.Sha256,
                        },
            };

            // a new file with the same name reuses the existing file info
            if (book.Location.FileInfo is not null && !fileUnchanged)
            {
                book.Location.FileInfo.FileSizeBytes = bookDto.Location.FileInfo!.FileSizeBytes;
                book.Location.FileInfo.MimeType = bookDto.Location.FileInfo.MimeType;
                book.Location.FileInfo.Sha256 = bookDto.Location.FileInfo.Sha256;
            }
        }

        // wipe & rebuild Categories (M:N)
        book.Categories.Clear();
        foreach (var name in bookDto.Categories.Select(c => c.Name).Distinct())
        {
            var category = await context.Categories
                .SingleOrDefaultAsync(c => c.Name == name)
                ?? new CategoryModel { Name = name };

            book.Categories.Add(new BookCategoryModel { Category = category });
        }

        // wipe & rebuild Tags (M:N)
        book.Tags.Clear();
        foreach (var name in bookDto.Tags.Select(c => c.Name).Distinct())
        {
            var tag = await context.Tags
                .SingleOrDefaultAsync(c => c.Name == name)
                ?? new TagModel { Name = name };

            book.Tags.Add(new BookTagModel { Tag = tag });
        }

        // commit
        await context.SaveChangesAsync();

        if (book.SeriesId != previousSeriesId)
        {
            await context.InheritLibrariesAsync([previousSeriesId], book.SeriesId);
        }

        await this.CleanupDatabase();

        return this.mapper.BookModelToBookDto(book);
    }

    /// <inheritdoc/>
    public async Task<BookEditsResultDTO> EditBooksAsync(IReadOnlyList<BookEditDTO> edits, bool preview = false)
    {
        ArgumentNullException.ThrowIfNull(edits);

        var succeeded = new List<EditedBookDTO>();
        var failed = new List<FailedBookEditDTO>();
        var created = new List<string>();
        var previousSeriesIds = new HashSet<Guid>();
        List<string> removedSeries;

        await using (var context = await this.dbContextFactory.CreateDbContextAsync())
        {
            // a preview does the same as the real edit, but is not committed
            await using var transaction = await context.Database.BeginTransactionAsync();

            foreach (var (edit, bookId) in edits.SelectMany(x => x.BookIds.Distinct(), (edit, bookId) => (edit, bookId)))
            {
                context.ChangeTracker.Clear();
                await transaction.CreateSavepointAsync(BookSavepoint);

                var bookCreated = new List<string>();
                try
                {
                    var book = !Guid.TryParse(bookId, out var id)
                        ? null
                        : await context.Books
                            .Include(x => x.Series)
                            .Include(x => x.Authors)
                                .ThenInclude(x => x.Author)
                            .Include(x => x.Categories)
                                .ThenInclude(x => x.Category)
                            .Include(x => x.Tags)
                                .ThenInclude(x => x.Tag)
                            .AsSplitQuery()
                            .FirstOrDefaultAsync(x => x.Id == id);
                    if (book is null)
                    {
                        failed.Add(new FailedBookEditDTO(bookId, "There is no book with this id."));
                        continue;
                    }

                    if (edit.Title is not null
                        && edit.Title.Trim() != book.Title
                        && (await GetDuplicatesAsync(context, new BookDTO { Id = book.Id, Title = edit.Title.Trim() })).Count > 0)
                    {
                        failed.Add(new FailedBookEditDTO(bookId, $"Another book already has the title '{edit.Title.Trim()}'."));
                        continue;
                    }

                    var previousSeriesId = book.SeriesId;
                    var changes = await EditBookAsync(context, book, edit, bookCreated);

                    succeeded.Add(new EditedBookDTO(book.Id, book.Title, changes));
                    created.AddRange(bookCreated);
                    if (book.SeriesId != previousSeriesId)
                    {
                        previousSeriesIds.Add(previousSeriesId);
                    }
                }
                catch (DbUpdateException)
                {
                    await transaction.RollbackToSavepointAsync(BookSavepoint);
                    failed.Add(new FailedBookEditDTO(bookId, "The book was changed by someone else at the same time. Try again."));
                }
            }

            removedSeries = await context.Series
                .Where(x => previousSeriesIds.Contains(x.Id) && !x.Books.Any())
                .OrderBy(x => x.Name)
                .Select(x => x.Name)
                .ToListAsync();

            if (!preview)
            {
                await transaction.CommitAsync();
            }
        }

        if (!preview && succeeded.Any(x => x.Changes.Count > 0))
        {
            // remove everything without books
            await this.CleanupDatabase();
        }

        return new BookEditsResultDTO(preview, succeeded, failed, created, removedSeries);
    }

    /// <inheritdoc/>
    public async Task<BookDTO?> DeleteBookAsync(Guid bookId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var book = await context.Books.FindAsync(bookId);
        if (book is null)
        {
            return null;
        }

        this.DeleteFiles(book.Id);

        context.Books.Remove(book);
        await context.SaveChangesAsync();

        await this.CleanupDatabase();

        return this.mapper.BookModelToBookDto(book);
    }

    /// <inheritdoc/>
    public async Task DeleteBooksAsync(List<Guid> bookIdsToDelete)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var books = await context.Books
            .Where(x => bookIdsToDelete.Contains(x.Id))
            .ToListAsync();

        foreach (var book in books)
        {
            this.DeleteFiles(book.Id);

            context.Books.Remove(book);
        }

        await context.SaveChangesAsync();

        await this.CleanupDatabase();
    }

    /// <inheritdoc/>
    public async Task<ImportResultDTO> ImportBookAsync(IFormFile file, Guid? userId = null, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (this.bookParserManager.IsBulkFile(file))
        {
            return await this.ImportBulkBookAsync(file, userId);
        }

        return await this.ImportSingleBookAsync(file, duplicateHandling, userId);
    }

    /// <inheritdoc/>
    public async Task<ImportResultDTO?> ImportBookFromAsinAsync(string asin, Guid? userId = null)
    {
        if (userId is not null)
        {
            var existing = await this.FindBookAsync(x => x.Location!.Url == asin);
            if (existing is not null)
            {
                return new ImportResultDTO { ImportedBooks = [await this.AddExistingBookAsync(existing.Id, existing.Title, userId.Value)] };
            }
        }

        var metadataScraper = (IAmazonScraper)this.metadataScraperManager.GetNewScraper(MetadataSources.Amazon);
        var metadata = await metadataScraper.ScrapeFromAsin(asin);
        if (metadata is null)
        {
            return null;
        }

        var importResult = new ImportResultDTO
        {
            IsBulkImport = false,
            Errors = [],
            ImportedBooks = [],
        };

        try
        {
            var bookDto = await this.CreateBookFromMetadata(metadata, MetadataSources.Amazon, userId);
            if (bookDto.Location is not null)
            {
                // add the asin to the location
                bookDto.Location.Url = asin;
                await this.UpdateBookAsync(bookDto.Id, bookDto);
            }

            importResult.ImportedBooks.Add(new ImportBookDTO
            {
                Id = bookDto.Id,
                Title = bookDto.Title,
            });
        }
        catch (DuplicateBookException ex) when (userId is not null && ex.Match is not null)
        {
            importResult.ImportedBooks.Add(await this.AddExistingBookAsync(ex.Match.Id, ex.Match.Title, userId.Value));
        }
        catch (InvalidOperationException ex) when (ex.Message == StaticConstants.DuplicateExceptionKey)
        {
            importResult.Errors.Add($"Already exists: \"{metadata.Title}\"");
        }

        return importResult;
    }

    /// <inheritdoc/>
    public async Task<bool> AddToLibraryAsync(Guid bookId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var seriesId = await context.Books
            .Where(x => x.Id == bookId)
            .Select(x => x.SeriesId)
            .FirstOrDefaultAsync();

        return await context.AddSeriesToLibraryAsync(seriesId, userId);
    }

    /// <inheritdoc/>
    public void DeleteFiles(Guid bookId) => this.bookStorage.DeleteDirectory(bookId);

    /// <inheritdoc/>
    public async Task<bool> BookFileExists(IFormFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var checksum = file.Checksum();

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Books
            .AsNoTracking()
            .Include(x => x.Location)
                .ThenInclude(x => x!.FileInfo)
            .AnyAsync(x => x.Location!.FileInfo!.Sha256 == checksum);
    }

    /// <inheritdoc/>
    public async Task CleanupDatabase()
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        // Authors
        var orphanAuthors = await context.Authors
            .Where(a => !context.BookAuthors.Any(ba => ba.AuthorId == a.Id))
            .ToListAsync();

        context.Authors.RemoveRange(orphanAuthors);

        // Series
        var orphanSeries = await context.Series
            .Where(s => !context.Books.Any(b => b.SeriesId == s.Id))
            .ToListAsync();

        context.Series.RemoveRange(orphanSeries);

        // Categories
        var orphanCategories = await context.Categories
            .Where(c => !context.BookCategories.Any(bc => bc.CategoryId == c.Id))
            .ToListAsync();

        context.Categories.RemoveRange(orphanCategories);

        // Tags
        var orphanTags = await context.Tags
            .Where(t => !context.BookTags.Any(bt => bt.TagId == t.Id))
            .ToListAsync();

        context.Tags.RemoveRange(orphanTags);

        // Location
        var orphanLocations = await context.Locations
            .Where(l => !context.Books
                .Include(x => x.Location)
                .Where(x => x.Location != null)
                .Any(b => b.Location!.Id == l.Id))
            .ToListAsync();

        context.Locations.RemoveRange(orphanLocations);

        // cover or location file
        var orphanFileInfos = await context.FileInfos
        .Where(fi =>
                !context.Books
                    .Include(x => x.Cover)
                    .Where(x => x.Cover != null)
                    .Any(b => b.Cover!.Id == fi.Id)
                && !context.Locations
                    .Include(x => x.FileInfo)
                    .Where(x => x.FileInfo != null)
                    .Any(l => l.FileInfo!.Id == fi.Id)
                && !context.FailedCloudFileImports.Any(f => f.FileInfoId == fi.Id))
            .ToListAsync();

        context.FileInfos.RemoveRange(orphanFileInfos);

        foreach (var fileInfo in orphanFileInfos)
        {
            this.bookStorage.DeleteFile(fileInfo.FilePath);
        }

        await context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task<AiGenerateCategoriesTagsResultDTO?> AiGenerateCategoriesTags(Guid bookId)
    {
        var book = await this.GetBookByIdAsync(bookId);
        if (book is null)
        {
            return null;
        }

        var title = book.Title;
        var description = string.IsNullOrWhiteSpace(book.Description) ? "(none)" : book.Description;
        var authors = book.Authors.Count > 0
            ? string.Join(", ", book.Authors.Select(x => $"{x.FirstName} {x.LastName}".Trim()))
            : "(none)";
        var series = book.Series?.Name ?? "(none)";
        var bookCategories = book.Categories ?? [];
        var bookTags = book.Tags ?? [];

        var libraryCategories = await this.categoriesLogic.GetCategoriesAsync(1, 100, CategorySortByDTO.Default, SortDirectionDTO.Desc, null);
        var libraryTags = await this.tagsLogic.GetTagsAsync(1, 100, TagSortByDTO.Default, SortDirectionDTO.Desc, null);

        var userPrompt = AiPrompts.GenerateCategoriesAndTagsFromBook_User(
            title,
            description,
            series,
            authors,
            bookCategories,
            bookTags,
            libraryCategories.Items,
            libraryTags.Items);

        return await this.aiManager.GetStructuredResponse<AiGenerateCategoriesTagsResultDTO>(userPrompt, AiPrompts.GenerateCategoriesAndTagsFromBook_System);
    }

    /// <inheritdoc/>
    public async Task<ReadingBookDTO?> MarkBookAsReading(Guid bookId, Guid? userId, ReadingLocationDTO? readingLocation)
    {
        if (bookId == Guid.Empty || userId is null || userId == Guid.Empty)
        {
            return null;
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var readingBook = await context.ReadingBooks
            .Where(x => x.BookId == bookId && x.UserId == userId)
            .FirstOrDefaultAsync();

        if (readingBook == null)
        {
            readingBook = new ReadingBooksModel
            {
                BookId = bookId,
                UserId = (Guid)userId,
                LastReadAt = DateTime.UtcNow,
            };
            context.ReadingBooks.Add(readingBook);
        }
        else
        {
            readingBook.LastReadAt = DateTime.UtcNow;
        }

        if (readingLocation is not null)
        {
            readingBook.CurrentSection = readingLocation.CurrentSection;
#pragma warning disable CS0618 // Preserve reading positions sent by older clients.
            readingBook.CurrentPage = readingLocation.CurrentPage;
#pragma warning restore CS0618
            readingBook.ContentOffset = readingLocation.ContentOffset;
        }

        await context.SaveChangesAsync();

        return this.mapper.ReadingBookModelToReadingBookDto(readingBook);
    }

    private static async Task<List<string>> EditBookAsync(KapitelShelfDBContext context, BookModel book, BookEditDTO edit, List<string> created)
    {
        var changes = new List<string>();
        EditDetails(book, edit, changes);

        var previousSeriesId = book.SeriesId;
        if (edit.SeriesName is not null)
        {
            await EditSeriesAsync(context, book, edit.SeriesName.Trim(), changes, created);
        }

        if (edit.Authors is not null)
        {
            await EditAuthorsAsync(context, book, edit.Authors, changes, created);
        }

        await EditCategoriesAsync(context, book, edit, changes, created);
        await EditTagsAsync(context, book, edit, changes, created);

        if (changes.Count > 0)
        {
            book.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }

        if (book.SeriesId != previousSeriesId)
        {
            await context.InheritLibrariesAsync([previousSeriesId], book.SeriesId);
        }

        return changes;
    }

    private static void EditDetails(BookModel book, BookEditDTO edit, List<string> changes)
    {
        var title = edit.Title?.Trim();
        if (title is not null && title != book.Title)
        {
            changes.Add($"title: {book.Title} -> {title}");
            book.Title = title;
        }

        var description = edit.Description?.Trim();
        if (description is not null && description != book.Description)
        {
            changes.Add($"description: {ShowText(book.Description)} -> {ShowText(description)}");
            book.Description = description;
        }

        if (edit.SeriesNumber is not null && edit.SeriesNumber != book.SeriesNumber)
        {
            changes.Add($"seriesNumber: {book.SeriesNumber} -> {edit.SeriesNumber}");
            book.SeriesNumber = edit.SeriesNumber.Value;
        }

        if (edit.PageCount is not null && edit.PageCount != book.PageNumber)
        {
            changes.Add($"pageCount: {ShowText(book.PageNumber?.ToString(CultureInfo.InvariantCulture))} -> {edit.PageCount}");
            book.PageNumber = edit.PageCount;
            book.IsPageNumberEstimated = false;
        }

        var releaseDate = Mapper.ToDateOnly(book.ReleaseDate);
        if (edit.ReleaseDate is not null && edit.ReleaseDate != releaseDate)
        {
            changes.Add($"releaseDate: {ShowText(releaseDate?.ToString("O", CultureInfo.InvariantCulture))} -> {edit.ReleaseDate.Value.ToString("O", CultureInfo.InvariantCulture)}");
            book.ReleaseDate = edit.ReleaseDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }
    }

    private static string ShowText(string? text) => string.IsNullOrWhiteSpace(text) ? "(none)" : text.Shorten(MaxShownTextLength);

    // The names of existing items are found in any case, so that "litrpg" does not become a second tag next to "LitRPG".
    private static async Task EditSeriesAsync(KapitelShelfDBContext context, BookModel book, string name, List<string> changes, List<string> created)
    {
        var series = await context.Series
            .FilterByExactName(name)
            .FirstOrDefaultAsync();
        if (series is null)
        {
            series = new SeriesModel { Name = name };
            context.Series.Add(series);
            created.Add($"series: {name}");
        }
        else if (series.Id == book.SeriesId)
        {
            return;
        }

        changes.Add($"series: {book.Series?.Name} -> {series.Name}");
        book.Series = series;
        book.SeriesId = series.Id;
    }

    private static async Task EditAuthorsAsync(KapitelShelfDBContext context, BookModel book, IReadOnlyList<string> authors, List<string> changes, List<string> created)
    {
        var names = new List<(string FirstName, string LastName)>();
        foreach (var author in authors.Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            // the full name can be split differently, depending on where it came from
            var existing = await context.Authors
                .FilterByExactName(author)
                .FirstOrDefaultAsync();
            if (existing is null)
            {
                created.Add($"author: {author}");
            }

            names.Add(existing is null ? Mapper.SplitName(author) : (existing.FirstName, existing.LastName));
        }

        var previous = book.Authors.OrderBy(x => x.Position).Select(x => x.Author).ToList();
        var models = await GetOrCreateAuthorsAsync(context, names);
        if (previous.Select(x => x.Id).SequenceEqual(models.Select(x => x.Id)))
        {
            return;
        }

        changes.Add($"authors: {ShowAuthors(previous)} -> {ShowAuthors(models)}");
        SetAuthors(book, models);
    }

    private static string ShowAuthors(List<AuthorModel> authors) =>
        authors.Count == 0 ? "(none)" : string.Join(", ", authors.Select(x => $"{x.FirstName} {x.LastName}".Trim()));

    private static async Task EditCategoriesAsync(KapitelShelfDBContext context, BookModel book, BookEditDTO edit, List<string> changes, List<string> created)
    {
        foreach (var name in NormalizeNames(edit.RemoveCategories))
        {
            foreach (var category in book.Categories.Where(x => IsSame(x.Category.Name, name)).ToList())
            {
                book.Categories.Remove(category);
                changes.Add($"category: -{category.Category.Name}");
            }
        }

        foreach (var name in NormalizeNames(edit.AddCategories).Where(name => !book.Categories.Any(x => IsSame(x.Category.Name, name))))
        {
            var category = await context.Categories
                .FilterByExactName(name)
                .FirstOrDefaultAsync();
            if (category is null)
            {
                category = new CategoryModel { Name = name };
                created.Add($"category: {name}");
            }

            book.Categories.Add(new BookCategoryModel { Category = category });
            changes.Add($"category: +{category.Name}");
        }
    }

    private static async Task EditTagsAsync(KapitelShelfDBContext context, BookModel book, BookEditDTO edit, List<string> changes, List<string> created)
    {
        foreach (var name in NormalizeNames(edit.RemoveTags))
        {
            foreach (var tag in book.Tags.Where(x => IsSame(x.Tag.Name, name)).ToList())
            {
                book.Tags.Remove(tag);
                changes.Add($"tag: -{tag.Tag.Name}");
            }
        }

        foreach (var name in NormalizeNames(edit.AddTags).Where(name => !book.Tags.Any(x => IsSame(x.Tag.Name, name))))
        {
            var tag = await context.Tags
                .FilterByExactName(name)
                .FirstOrDefaultAsync();
            if (tag is null)
            {
                tag = new TagModel { Name = name };
                created.Add($"tag: {name}");
            }

            book.Tags.Add(new BookTagModel { Tag = tag });
            changes.Add($"tag: +{tag.Name}");
        }
    }

    private static List<string> NormalizeNames(IReadOnlyList<string>? names) =>
        (names ?? []).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static bool IsSame(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    private static HashSet<string> AuthorNames(IEnumerable<(string FirstName, string LastName)> authors) =>
        authors
            .Select(x => $"{x.FirstName} {x.LastName}".Trim())
            .Where(x => x.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Get the authors by their names in the given order, creating the missing ones.
    /// Authors without a name are ignored and every author is only returned once.
    /// </summary>
    private static async Task<List<AuthorModel>> GetOrCreateAuthorsAsync(KapitelShelfDBContext context, IEnumerable<(string FirstName, string LastName)> names)
    {
        var uniqueNames = names
            .Select(x => (FirstName: x.FirstName?.Trim() ?? string.Empty, LastName: x.LastName?.Trim() ?? string.Empty))
            .Where(x => x.FirstName.Length > 0 || x.LastName.Length > 0)

            // the full name can be split differently, depending on where it came from
            .DistinctBy(x => $"{x.FirstName} {x.LastName}".Trim())
            .ToList();

        var authors = new List<AuthorModel>();
        foreach (var (firstName, lastName) in uniqueNames)
        {
            var author = await context.Authors
                .FirstOrDefaultAsync(x => x.FirstName == firstName && x.LastName == lastName);

            if (author is null)
            {
                author = new AuthorModel
                {
                    FirstName = firstName,
                    LastName = lastName,
                };
                context.Authors.Add(author);
            }

            authors.Add(author);
        }

        return authors;
    }

    /// <summary>
    /// Set the authors of the book, using the order of the list as position.
    /// </summary>
    private static void SetAuthors(BookModel book, List<AuthorModel> authors)
    {
        var existing = book.Authors.ToDictionary(x => x.AuthorId);

        foreach (var removed in existing.Values.Where(x => authors.All(author => author.Id != x.AuthorId)))
        {
            book.Authors.Remove(removed);
        }

        for (var position = 0; position < authors.Count; position++)
        {
            if (existing.TryGetValue(authors[position].Id, out var bookAuthor))
            {
                bookAuthor.Position = position;
                continue;
            }

            book.Authors.Add(new BookAuthorModel
            {
                Author = authors[position],
                Position = position,
            });
        }
    }

    /// <summary>
    /// Find the existing book that is meant by a new one.
    /// </summary>
    /// <param name="book">The new book.</param>
    /// <param name="duplicates">The existing books with the same title or location.</param>
    /// <returns>The existing book, or null if the authors differ or if several books match.</returns>
    private static BookModel? FindMatch(BookDTO book, IList<BookModel> duplicates)
    {
        var url = book.Location?.Url;
        var sameLocation = string.IsNullOrEmpty(url) ? null : duplicates.FirstOrDefault(x => x.Location?.Url == url);
        if (sameLocation is not null)
        {
            return sameLocation;
        }

        var authors = AuthorNames(book.Authors.Select(x => (x.FirstName, x.LastName)));
        var candidates = duplicates
            .Select(x => (Book: x, Authors: AuthorNames(x.Authors.Select(a => (a.Author.FirstName, a.Author.LastName)))))
            .ToList();

        var sameAuthor = candidates.Where(x => x.Authors.Overlaps(authors)).ToList();
        if (sameAuthor.Count > 0)
        {
            return sameAuthor.Count == 1 ? sameAuthor[0].Book : null;
        }

        var unknownAuthor = candidates.Where(x => authors.Count == 0 || x.Authors.Count == 0).ToList();
        return unknownAuthor.Count == 1 ? unknownAuthor[0].Book : null;
    }

    private static async Task<IList<BookModel>> GetDuplicatesAsync(KapitelShelfDBContext context, BookDTO book)
    {
        var localUrl = book.Location?.Url;

#pragma warning disable CS8602 // Dereference of a possibly null reference.
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons
#pragma warning disable CA1304 // Specify CultureInfo
#pragma warning disable CA1311 // Specify a culture or use an invariant version
        return await context.Books
            .AsNoTracking()
            .Include(x => x.Location)
                .ThenInclude(x => x.FileInfo)
            .Include(x => x.Authors)
                .ThenInclude(x => x.Author)
            .AsSingleQuery()
            .Where(x =>
                (x.Title.ToLower() == book.Title.ToLower() ||
                (localUrl != null && x.Location.Url == localUrl)) &&
                x.Id != book.Id)
            .ToListAsync();
#pragma warning restore CA1311 // Specify a culture or use an invariant version
#pragma warning restore CA1304 // Specify CultureInfo
#pragma warning restore CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons
#pragma warning restore CS8602 // Dereference of a possibly null reference.
    }

    private async Task<BookModel?> FindBookAsync(Expression<Func<BookModel, bool>> predicate)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Books
            .AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(predicate);
    }

    private async Task<ImportBookDTO> AddExistingBookAsync(Guid bookId, string title, Guid userId)
    {
        await this.AddToLibraryAsync(bookId, userId);

        return new ImportBookDTO
        {
            Id = bookId,
            Title = title,
            AlreadyExisted = true,
        };
    }

    private async Task<IList<BookModel>> GetDuplicatesAsync(BookDTO book)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await GetDuplicatesAsync(context, book);
    }

    private async Task<BookDTO> CreateBookFromFile(BookParsingResult parsingResult, IFormFile file, Guid? userId)
    {
        // duplicates are already handled by the import
        var bookDto = await this.CreateBookAsync(this.mapper.BookDtoToCreateBookDto(parsingResult.Book), allowDuplicate: true, userId);
        ArgumentNullException.ThrowIfNull(bookDto);

        try
        {
            return await this.CompleteImportedBook(bookDto, parsingResult, file);
        }
        catch
        {
            // don't leave a book without its file behind
            await this.DeleteBookAsync(bookDto.Id);
            throw;
        }
    }

    /// <summary>
    /// Set the file of an existing book, its previous file is deleted.
    /// </summary>
    private async Task SetBookFile(Guid bookId, BookParsingResult parsingResult, IFormFile file)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var book = await context.Books
            .Include(x => x.Cover)
            .Include(x => x.Location)
                .ThenInclude(x => x!.FileInfo)
            .AsSingleQuery()
            .SingleAsync(x => x.Id == bookId);

        if (book.Cover is null && parsingResult.CoverFile is not null)
        {
            var cover = await this.bookStorage.Save(bookId, parsingResult.CoverFile);
            book.Cover = new FileInfoModel
            {
                FilePath = cover.FilePath,
                FileSizeBytes = cover.FileSizeBytes,
                MimeType = cover.MimeType,
                Sha256 = cover.Sha256,
            };
        }

        // keep page numbers that were set by the user
        if (parsingResult.Book.PageNumber is not null && (book.PageNumber is null || book.IsPageNumberEstimated))
        {
            book.PageNumber = parsingResult.Book.PageNumber;
            book.IsPageNumberEstimated = parsingResult.Book.IsPageNumberEstimated;
        }

        var savedFile = await this.bookStorage.Save(bookId, file);

        book.Location ??= new LocationModel { Type = LocationType.KapitelShelf };

        // update the existing file info, because the new file can have the same path
        var previousFilePath = book.Location.FileInfo?.FilePath;
        book.Location.FileInfo ??= new FileInfoModel();
        book.Location.FileInfo.FilePath = savedFile.FilePath;
        book.Location.FileInfo.FileSizeBytes = savedFile.FileSizeBytes;
        book.Location.FileInfo.MimeType = savedFile.MimeType;
        book.Location.FileInfo.Sha256 = savedFile.Sha256;
        book.Location.CloudStorageId = null;
        book.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        if (previousFilePath is not null && previousFilePath != savedFile.FilePath)
        {
            this.bookStorage.DeleteFile(previousFilePath);
        }
    }

    private async Task<BookDTO> CreateBookFromParsingResult(BookParsingResult parsingResult, Guid? userId)
    {
        // create book
        var createBookDto = this.mapper.BookDtoToCreateBookDto(parsingResult.Book);
        var bookDto = await this.CreateBookAsync(createBookDto, userId: userId);
        ArgumentNullException.ThrowIfNull(bookDto);

        return await this.CompleteImportedBook(bookDto, parsingResult, null);
    }

    private async Task<BookDTO> CompleteImportedBook(BookDTO bookDto, BookParsingResult parsingResult, IFormFile? file)
    {
        // save cover file
        if (parsingResult.CoverFile is not null)
        {
            var cover = await this.bookStorage.Save(bookDto.Id, parsingResult.CoverFile);
            bookDto.Cover = cover;
        }

        // save book file
        FileInfoDTO? locationFile = null;
        if (file is not null)
        {
            locationFile = await this.bookStorage.Save(bookDto.Id, file);
        }

        bookDto.Location = new LocationDTO
        {
            Type = LocationTypeDTO.KapitelShelf,
            Url = null,
            FileInfo = locationFile,
        };

        // automatically generate categories and tags if ai is enabled
        if (await this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration))
        {
            var generatedMetadata = await this.AiGenerateCategoriesTags(bookDto.Id);
            if (generatedMetadata is not null)
            {
                bookDto.Categories = generatedMetadata.Categories.Select(x => new CategoryDTO { Name = x }).ToList();
                bookDto.Tags = generatedMetadata.Tags.Select(x => new TagDTO { Name = x }).ToList();
            }
        }

        // update book with new cover and file
        await this.UpdateBookAsync(bookDto.Id, bookDto);

        return bookDto;
    }

    private async Task<BookDTO> CreateBookFromMetadata(MetadataDTO metadata, MetadataSources source, Guid? userId)
    {
        // create book
        var createBookDto = this.mapper.MetadataDtoToCreateBookDto(metadata);
        var bookDto = await this.CreateBookAsync(createBookDto, userId: userId);
        ArgumentNullException.ThrowIfNull(bookDto);

        // save cover file
        var coverFile = await metadata.DownloadCover();
        if (coverFile is not null)
        {
            var cover = await this.bookStorage.Save(bookDto.Id, coverFile);
            bookDto.Cover = cover;
        }

        bookDto.Location = new LocationDTO
        {
            Type = this.mapper.MetadataSourceToLocationTypeDto(source),
        };

        // automatically generate categories and tags if ai is enabled
        if (await this.aiManager.FeatureEnabled(AiFeatures.BookImportMetadataGeneration))
        {
            var generatedMetadata = await this.AiGenerateCategoriesTags(bookDto.Id);
            if (generatedMetadata is not null)
            {
                bookDto.Categories = generatedMetadata.Categories.Select(x => new CategoryDTO { Name = x }).ToList();
                bookDto.Tags = generatedMetadata.Tags.Select(x => new TagDTO { Name = x }).ToList();
            }
        }

        // update book with new cover and location
        await this.UpdateBookAsync(bookDto.Id, bookDto);

        return bookDto;
    }

    private async Task<ImportResultDTO> ImportSingleBookAsync(IFormFile file, DuplicateHandlingDTO duplicateHandling, Guid? userId)
    {
        if (userId is not null)
        {
            // the same file always belongs to the same book, even if its title was changed
            var checksum = file.Checksum();
            var bookWithFile = await this.FindBookAsync(x => x.Location!.FileInfo!.Sha256 == checksum);
            if (bookWithFile is not null)
            {
                return new ImportResultDTO { ImportedBooks = [await this.AddExistingBookAsync(bookWithFile.Id, bookWithFile.Title, userId.Value)] };
            }
        }

        var parsingResult = await this.bookParserManager.Parse(file);
        if (string.IsNullOrWhiteSpace(parsingResult.Book.Title))
        {
            parsingResult.Book.Title = Path.GetFileNameWithoutExtension(file.FileName);
        }

        var importResult = new ImportResultDTO
        {
            IsBulkImport = false,
            Errors = [],
            ImportedBooks = [],
        };

        var title = parsingResult.Book.Title;
        var duplicates = duplicateHandling == DuplicateHandlingDTO.CreateNew
            ? []
            : await this.GetDuplicatesAsync(parsingResult.Book);

        if (duplicates.Count == 0)
        {
            var bookDto = await this.CreateBookFromFile(parsingResult, file, userId);
            importResult.ImportedBooks.Add(new ImportBookDTO
            {
                Id = bookDto.Id,
                Title = bookDto.Title,
            });
            return importResult;
        }

        // scans of cloud storages have no user, their conflicts are resolved in the list of failed imports
        var match = userId is null ? null : FindMatch(parsingResult.Book, duplicates);
        if (match is not null)
        {
            var isMissingFile = match.Location is null
                || (match.Location.Type == LocationType.KapitelShelf && match.Location.FileInfo is null);
            if (isMissingFile)
            {
                await this.SetBookFile(match.Id, parsingResult, file);
            }

            importResult.ImportedBooks.Add(await this.AddExistingBookAsync(match.Id, match.Title, userId!.Value));
            return importResult;
        }

        if (duplicates.Count > 1)
        {
            importResult.Errors.Add($"Already exists multiple times: \"{title}\"");
            importResult.ErrorReason = ImportErrorReasonDTO.MultipleBooks;
            return importResult;
        }

        var existingBook = duplicates[0];
        if (userId is null && existingBook.Location is not null && existingBook.Location.Type != LocationType.KapitelShelf)
        {
            // e.g. a physical or Kindle book
            importResult.Errors.Add($"Already exists with another location: \"{title}\"");
            importResult.ErrorReason = ImportErrorReasonDTO.OtherLocation;
            return importResult;
        }

        // it could be another book with the same title, so also don't add the file to a book without a file
        var authors = AuthorNames(parsingResult.Book.Authors.Select(x => (x.FirstName, x.LastName)));
        var existingAuthors = AuthorNames(existingBook.Authors.Select(x => (x.Author.FirstName, x.Author.LastName)));
        var differentAuthor = authors.Count > 0 && existingAuthors.Count > 0 && !authors.Overlaps(existingAuthors);
        if (differentAuthor && duplicateHandling != DuplicateHandlingDTO.ReplaceFile)
        {
            importResult.Errors.Add($"Already exists with a different author: \"{title}\" (existing book: {string.Join(", ", existingAuthors)}; file: {string.Join(", ", authors)})");
            importResult.ErrorReason = ImportErrorReasonDTO.DifferentFile;
            return importResult;
        }

        if (existingBook.Location?.FileInfo is not null && duplicateHandling != DuplicateHandlingDTO.ReplaceFile)
        {
            importResult.Errors.Add($"Already exists with a different file: \"{title}\"");
            importResult.ErrorReason = ImportErrorReasonDTO.DifferentFile;
            return importResult;
        }

        await this.SetBookFile(existingBook.Id, parsingResult, file);
        importResult.ImportedBooks.Add(new ImportBookDTO
        {
            Id = existingBook.Id,
            Title = existingBook.Title,
        });

        return importResult;
    }

    private async Task<ImportResultDTO> ImportBulkBookAsync(IFormFile file, Guid? userId = null)
    {
        var importResult = new ImportResultDTO
        {
            IsBulkImport = true,
            Errors = [],
            ImportedBooks = [],
        };

        var bulkResults = await this.bookParserManager.ParseBulk(file);
        foreach (var bulkResult in bulkResults)
        {
            try
            {
                var bookDto = await this.CreateBookFromParsingResult(bulkResult, userId);
                importResult.ImportedBooks.Add(new ImportBookDTO
                {
                    Id = bookDto.Id,
                    Title = bookDto.Title,
                });
            }
            catch (DuplicateBookException ex) when (userId is not null && ex.Match is not null)
            {
                importResult.ImportedBooks.Add(await this.AddExistingBookAsync(ex.Match.Id, ex.Match.Title, userId.Value));
            }
            catch (InvalidOperationException ex) when (ex.Message == StaticConstants.DuplicateExceptionKey)
            {
                importResult.Errors.Add($"Already exists: \"{bulkResult.Book.Title}\"");
            }
        }

        if (importResult.Errors.Count > 0)
        {
            var importErrorsText = string.Join("\n- ", importResult.Errors);

            _ = this.notifications.AddNotification(
                "BookBulkImportFailed",
                titleArgs: [importResult.Errors.Count],
                messageArgs: [importErrorsText],
                type: NotificationTypeDto.Error,
                severity: NotificationSeverityDto.Medium,
                source: "Book Import",
                userId: userId);
        }

        var existingTitles = importResult.ImportedBooks
            .Where(x => x.AlreadyExisted)
            .Select(x => x.Title)
            .ToList();
        if (existingTitles.Count > 0)
        {
            _ = this.notifications.AddNotification(
                "BookBulkImportExisting",
                titleArgs: [existingTitles.Count],
                messageArgs: [string.Join("\n- ", existingTitles)],
                type: NotificationTypeDto.Info,
                severity: NotificationSeverityDto.Low,
                source: "Book Import",
                userId: userId);
        }

        return importResult;
    }

    private async Task MarkBookAsVisited(Guid bookId, Guid? userId = null)
    {
        if (bookId == Guid.Empty || userId is null || userId == Guid.Empty)
        {
            return;
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var visitedBook = await context.VisitedBooks
            .Where(x => x.BookId == bookId && x.UserId == userId)
            .FirstOrDefaultAsync();

        if (visitedBook == null)
        {
            context.VisitedBooks.Add(new VisitedBooksModel
            {
                BookId = bookId,
                UserId = (Guid)userId,
                VisitedAt = DateTime.UtcNow,
            });
        }
        else
        {
            visitedBook.VisitedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();
    }
}
