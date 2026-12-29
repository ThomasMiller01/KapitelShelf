// <copyright file="LibraryTools.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Settings;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp.Tools;

/// <summary>
/// The MCP tools to search and explore the library.
/// </summary>
/// <remarks>
/// Assistants choose the tools and arguments by the descriptions, so keep them short, and only mention what is not obvious.
/// </remarks>
/// <param name="booksLogic">The books logic.</param>
/// <param name="seriesLogic">The series logic.</param>
/// <param name="authorsLogic">The authors logic.</param>
/// <param name="categoriesLogic">The categories logic.</param>
/// <param name="tagsLogic">The tags logic.</param>
/// <param name="shelvesLogic">The shelves logic.</param>
/// <param name="usersLogic">The users logic.</param>
/// <param name="watchlistLogic">The watchlist logic.</param>
/// <param name="settings">The settings.</param>
[McpServerToolType]
public class LibraryTools(
    IBooksLogic booksLogic,
    ISeriesLogic seriesLogic,
    IAuthorsLogic authorsLogic,
    ICategoriesLogic categoriesLogic,
    ITagsLogic tagsLogic,
    IShelvesLogic shelvesLogic,
    IUsersLogic usersLogic,
    IWatchlistLogic watchlistLogic,
    KapitelShelfSettings settings)
{
    /// <summary>
    /// The maximum number of items on a page.
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// The maximum number of pages.
    /// </summary>
    public const int MaxPage = int.MaxValue / MaxPageSize;

    /// <summary>
    /// The maximum length of a search term or name.
    /// </summary>
    public const int MaxQueryLength = 200;

    internal const int DefaultPageSize = 20;
    internal const string PageDescription = "The page to get, starting at 1.";
    internal const string PageSizeDescription = "The number of items per page.";

    // enough to find out what a book is about
    private const int MaxDescriptionLength = 500;

    private const string AllBooksDescription = "Search all books in KapitelShelf, not only the library of the user. Only use it if the user asks for books outside of their library.";
    private const string NameQueryDescription = "The name to search for, typos are allowed. Leave it out to list all.";
    private const string NotInLibraryHint = "This only searched the library of the user. If they also want other books in KapitelShelf, set includeAllBooks to true.";

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly ISeriesLogic seriesLogic = seriesLogic;

    private readonly IAuthorsLogic authorsLogic = authorsLogic;

    private readonly ICategoriesLogic categoriesLogic = categoriesLogic;

    private readonly ITagsLogic tagsLogic = tagsLogic;

    private readonly IShelvesLogic shelvesLogic = shelvesLogic;

    private readonly IUsersLogic usersLogic = usersLogic;

    private readonly IWatchlistLogic watchlistLogic = watchlistLogic;

    private readonly KapitelShelfSettings settings = settings;

    /// <summary>
    /// Search or list books.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="author">Only books of this author.</param>
    /// <param name="category">Only books in this category.</param>
    /// <param name="tag">Only books with this tag.</param>
    /// <param name="missingMetadata">Only books that are missing at least one of these.</param>
    /// <param name="sortBy">The field to sort by.</param>
    /// <param name="descending">Whether to sort in descending order.</param>
    /// <param name="includeAllBooks">Whether to include books outside of the library.</param>
    /// <param name="includeDescriptions">Whether to include the descriptions.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The books.</returns>
    [McpServerTool(Name = "search_books", Title = "Search books", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Search, filter and sort books. All filters are combined. Without filters, all books are listed. To only count books, use a pageSize of 1 and read totalCount.")]
    public async Task<McpPageDTO<McpBookDTO>> SearchBooks(
        ClaimsPrincipal user,
        [MaxLength(MaxQueryLength), Description("Search in title, description, series, authors, categories and tags. Use it for titles and topics, with few and correctly spelled words. It can also return loosely related books, so prefer the filters below for a certain author, category or tag.")] string? query = null,
        [MaxLength(MaxQueryLength), Description("Only books of the author with this full name, as returned by search_authors.")] string? author = null,
        [MaxLength(MaxQueryLength), Description("Only books in the category with this name, as returned by search_categories.")] string? category = null,
        [MaxLength(MaxQueryLength), Description("Only books with the tag with this name, as returned by search_tags.")] string? tag = null,
        [Description("Only books that are missing at least one of these.")] MissingMetadataDTO[]? missingMetadata = null,
        [Description("Default sorts by the best match if there is a query, otherwise by title. Rating is the average rating of all users.")] BookSortByDTO sortBy = BookSortByDTO.Default,
        [Description("Sort in descending order, for example to get the longest, newest or best rated books first. Has no effect on the best match.")] bool descending = false,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description("Include the beginning of each description, for example to choose categories and tags for many books without calling get_book for each of them.")] bool includeDescriptions = false,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query, nameof(query));
        var metadata = new BookMetadataFilterDTO(NormalizeQuery(author, nameof(author)), NormalizeQuery(category, nameof(category)), NormalizeQuery(tag, nameof(tag)));
        if (filter is null && sortBy == BookSortByDTO.Default)
        {
            sortBy = BookSortByDTO.Title;
        }

        var sortDirection = descending ? SortDirectionDTO.Desc : SortDirectionDTO.Asc;
        var books = await this.booksLogic.GetBooksAsync(page, pageSize, sortBy, sortDirection, filter, GetLibrary(user, includeAllBooks), missingMetadata, metadata);

        var hints = new List<string>();
        if (filter is not null)
        {
            hints.Add("Check the spelling of the query, or use fewer words.");
        }

        if (metadata != new BookMetadataFilterDTO())
        {
            hints.Add("The author, category and tag must match a full name. Find it with search_authors, search_categories or search_tags.");
        }

        if (!includeAllBooks)
        {
            hints.Add(NotInLibraryHint);
        }

        return ToPage(books, page, pageSize, x => ToBook(x, GetProfileId(user), includeDescriptions), string.Join(' ', hints));
    }

    /// <summary>
    /// Get the details of a book.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="bookId">The book id.</param>
    /// <returns>The book details.</returns>
    [McpServerTool(Name = "get_book", Title = "Get book details", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Get a book with its full description, its location, a link, and the notes of the user. Lists already contain all other metadata.")]
    public async Task<McpBookDetailsDTO> GetBook(
        ClaimsPrincipal user,
        [Description("The id of the book, from a list of books.")] string bookId)
    {
        // without the profile, otherwise the book is added to the recently visited books
        var book = await this.booksLogic.GetBookByIdAsync(ParseId(bookId, nameof(bookId)))
            ?? throw new McpException($"There is no book with the id '{bookId}'. Use search_books to find the id.");
        var url = this.settings.GetFrontendUrl() is { } frontendUrl ? $"{frontendUrl.TrimEnd('/')}/library/books/{book.Id}" : null;
        return Mapper.BookDtoToMcpBookDetailsDto(book, GetProfileId(user), url);
    }

    /// <summary>
    /// Search or list series.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="includeAllBooks">Whether to include series outside of the library.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The series.</returns>
    [McpServerTool(Name = "search_series", Title = "Search series", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Search or list series. Every book belongs to a series, a standalone book usually has its own one. Use the id with list_series_books.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchSeries(
        ClaimsPrincipal user,
        [MaxLength(MaxQueryLength), Description(NameQueryDescription)] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query, nameof(query));
        var sortBy = filter is null ? SeriesSortByDTO.Name : SeriesSortByDTO.Default;
        var series = await this.seriesLogic.GetSeriesAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(series, page, pageSize, ToItem, includeAllBooks ? null : NotInLibraryHint);
    }

    /// <summary>
    /// List the books in a series.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The books.</returns>
    [McpServerTool(Name = "list_series_books", Title = "List books in a series", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the books in a series, ordered by volume.")]
    public async Task<McpPageDTO<McpBookDTO>> ListSeriesBooks(
        ClaimsPrincipal user,
        [Description("The id of the series, from search_series or the seriesId of a book.")] string seriesId,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var id = ParseId(seriesId, nameof(seriesId));
        var series = await this.seriesLogic.GetSeriesByIdAsync(id)
            ?? throw new McpException($"There is no series with the id '{seriesId}'. Use search_series to find the id.");
        var books = await this.seriesLogic.GetBooksBySeriesIdAsync(id, page, pageSize);
        return ToPage(books, page, pageSize, x => Mapper.BookDtoToMcpBookDto(x, GetProfileId(user)) with { SeriesName = series.Name });
    }

    /// <summary>
    /// Search or list authors.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="includeAllBooks">Whether to include authors outside of the library.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The authors.</returns>
    [McpServerTool(Name = "search_authors", Title = "Search authors", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Search or list authors. To get the books of an author, pass the name as author to search_books.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchAuthors(
        ClaimsPrincipal user,
        [MaxLength(MaxQueryLength), Description(NameQueryDescription)] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query, nameof(query));
        var sortBy = filter is null ? AuthorSortByDTO.LastName : AuthorSortByDTO.Default;
        var authors = await this.authorsLogic.GetAuthorsAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(authors, page, pageSize, x => new McpItemDTO(Mapper.AuthorDtoToName(x), x.TotalBooks, x.Id), includeAllBooks ? null : NotInLibraryHint);
    }

    /// <summary>
    /// Search or list categories.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="includeAllBooks">Whether to include categories outside of the library.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The categories.</returns>
    [McpServerTool(Name = "search_categories", Title = "Search categories", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Search or list categories. To get the books in a category, pass the name as category to search_books.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchCategories(
        ClaimsPrincipal user,
        [MaxLength(MaxQueryLength), Description(NameQueryDescription)] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query, nameof(query));
        var sortBy = filter is null ? CategorySortByDTO.Name : CategorySortByDTO.Default;
        var categories = await this.categoriesLogic.GetCategoriesAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(categories, page, pageSize, x => new McpItemDTO(x.Name, x.TotalBooks, x.Id), includeAllBooks ? null : NotInLibraryHint);
    }

    /// <summary>
    /// Search or list tags.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="includeAllBooks">Whether to include tags outside of the library.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The tags.</returns>
    [McpServerTool(Name = "search_tags", Title = "Search tags", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Search or list tags. To get the books with a tag, pass the name as tag to search_books.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchTags(
        ClaimsPrincipal user,
        [MaxLength(MaxQueryLength), Description(NameQueryDescription)] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query, nameof(query));
        var sortBy = filter is null ? TagSortByDTO.Name : TagSortByDTO.Default;
        var tags = await this.tagsLogic.GetTagsAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(tags, page, pageSize, x => new McpItemDTO(x.Name, x.TotalBooks, x.Id), includeAllBooks ? null : NotInLibraryHint);
    }

    /// <summary>
    /// List the shelves.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="seriesId">Only shelves with this series.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The shelves.</returns>
    [McpServerTool(Name = "list_shelves", Title = "List shelves", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the shelves of the user, including the ones that others share with them. Users group whole series on shelves. Use the id with list_shelf_series.")]
    public async Task<McpPageDTO<McpShelfDTO>> ListShelves(
        ClaimsPrincipal user,
        [Description("Only shelves that contain the series with this id.")] string? seriesId = null,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        Guid? series = string.IsNullOrWhiteSpace(seriesId) ? null : ParseId(seriesId, nameof(seriesId));
        if (series is not null && await this.seriesLogic.GetSeriesByIdAsync(series.Value) is null)
        {
            throw new McpException($"There is no series with the id '{seriesId}'. Use search_series to find the id.");
        }

        var shelves = await this.shelvesLogic.GetShelvesAsync(GetProfileId(user), series);
        return ToPage(TakePage(shelves, page, pageSize), page, pageSize, ToShelf);
    }

    /// <summary>
    /// List the series on a shelf.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The series.</returns>
    [McpServerTool(Name = "list_shelf_series", Title = "List series on a shelf", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("List all series on a shelf in their order, even if they are not in the library of the user.")]
    public async Task<McpPageDTO<McpItemDTO>> ListShelfSeries(
        ClaimsPrincipal user,
        [Description("The id of the shelf, from list_shelves.")] string shelfId,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var series = await this.shelvesLogic.GetSeriesAsync(ParseId(shelfId, nameof(shelfId)), GetProfileId(user), page, pageSize)
            ?? throw UnknownShelf(shelfId);
        return ToPage(series, page, pageSize, ToItem);
    }

    /// <summary>
    /// List the books the user read last.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The books.</returns>
    [McpServerTool(Name = "list_recently_read_books", Title = "List recently read books", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the books the user opened in the KapitelShelf reader, the last read first. Books read elsewhere, such as physical books, are not included.")]
    public async Task<McpPageDTO<McpBookDTO>> ListRecentlyReadBooks(
        ClaimsPrincipal user,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var profileId = GetProfileId(user);
        var books = await this.usersLogic.GetLastReadBooksAsync(profileId, page, pageSize);
        return ToPage(books, page, pageSize, x => Mapper.BookDtoToMcpBookDto(x, profileId));
    }

    /// <summary>
    /// List the watched series.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The series with their new volumes.</returns>
    [McpServerTool(Name = "list_watchlist", Title = "List watchlist", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the series the user watches for new volumes, together with new and upcoming volumes that are not in KapitelShelf yet. Series with new volumes come first.")]
    public async Task<McpPageDTO<McpWatchedSeriesDTO>> ListWatchlist(
        ClaimsPrincipal user,
        [Range(1, MaxPage), Description(PageDescription)] int page = 1,
        [Range(1, MaxPageSize), Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var watchlist = await this.watchlistLogic.GetWatchlistAsync(GetProfileId(user));
        return ToPage(TakePage(watchlist, page, pageSize), page, pageSize, Mapper.WatchlistDtoToMcpWatchedSeriesDto);
    }

    internal static Guid GetProfileId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(AccessTokenAuthenticationHandler.ProfileClaim)!);

    // the messages of these exceptions are shown to the assistant, other exceptions are hidden
    internal static Guid ParseId(string id, string name) =>
        Guid.TryParse(id, out var result) ? result : throw new McpException($"'{name}' must be a valid id, but was '{id}'.");

    internal static List<Guid> ParseIds(string[]? ids, string name) =>
        (ids ?? []).Select(x => ParseId(x, name)).Distinct().ToList();

    internal static McpException UnknownShelf(string shelfId) => new($"There is no shelf with the id '{shelfId}'. Use list_shelves to find the id.");

    internal static void ValidatePage(int page, int pageSize)
    {
        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new McpException($"'pageSize' must be between 1 and {MaxPageSize}.");
        }

        if (page is < 1 or > MaxPage)
        {
            throw new McpException($"'page' must be between 1 and {MaxPage}.");
        }
    }

    internal static PagedResult<T> TakePage<T>(List<T> items, int page, int pageSize) => new()
    {
        Items = items.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
        TotalCount = items.Count,
    };

    internal static McpPageDTO<TResult> ToPage<T, TResult>(PagedResult<T> result, int page, int pageSize, Func<T, TResult> map, string? emptyHint = null) => new(
        result.Items.Select(map).ToList(),
        page,
        (int)Math.Ceiling(result.TotalCount / (double)pageSize),
        result.TotalCount,
        result.TotalCount == 0 && !string.IsNullOrEmpty(emptyHint) ? emptyHint : null);

    internal static McpShelfDTO ToShelf(ShelfDTO shelf) => new(shelf.Id, shelf.Name, shelf.Owner.Username, shelf.TotalSeries, shelf.Description);

    private static McpBookDTO ToBook(BookDTO book, Guid profileId, bool includeDescription)
    {
        var result = Mapper.BookDtoToMcpBookDto(book, profileId);
        return includeDescription && !string.IsNullOrWhiteSpace(book.Description)
            ? result with { Description = book.Description.Shorten(MaxDescriptionLength) }
            : result;
    }

    private static McpItemDTO ToItem(SeriesDTO series) => new(series.Name, series.TotalBooks, series.Id);

    private static Guid? GetLibrary(ClaimsPrincipal user, bool includeAllBooks) => includeAllBooks ? null : GetProfileId(user);

    private static string? NormalizeQuery(string? query, string name)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        return query.Length <= MaxQueryLength ? query.Trim() : throw new McpException($"'{name}' must not be longer than {MaxQueryLength} characters.");
    }
}
