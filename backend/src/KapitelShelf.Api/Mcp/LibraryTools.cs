// <copyright file="LibraryTools.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;
using System.Security.Claims;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// The MCP tools to search and explore the library.
/// </summary>
/// <param name="booksLogic">The books logic.</param>
/// <param name="seriesLogic">The series logic.</param>
/// <param name="authorsLogic">The authors logic.</param>
/// <param name="categoriesLogic">The categories logic.</param>
/// <param name="tagsLogic">The tags logic.</param>
/// <param name="shelvesLogic">The shelves logic.</param>
[McpServerToolType]
public class LibraryTools(
    IBooksLogic booksLogic,
    ISeriesLogic seriesLogic,
    IAuthorsLogic authorsLogic,
    ICategoriesLogic categoriesLogic,
    ITagsLogic tagsLogic,
    IShelvesLogic shelvesLogic)
{
    /// <summary>
    /// The maximum number of items on a page.
    /// </summary>
    public const int MaxPageSize = 50;

    private const int DefaultPageSize = 20;

    private const string AllBooksDescription = "Include all books in KapitelShelf instead of only the library of the user.";
    private const string PageDescription = "The page to get, starting at 1.";
    private const string PageSizeDescription = "The number of items per page, from 1 to 50.";

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly ISeriesLogic seriesLogic = seriesLogic;

    private readonly IAuthorsLogic authorsLogic = authorsLogic;

    private readonly ICategoriesLogic categoriesLogic = categoriesLogic;

    private readonly ITagsLogic tagsLogic = tagsLogic;

    private readonly IShelvesLogic shelvesLogic = shelvesLogic;

    /// <summary>
    /// Search or list books.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="query">The search term.</param>
    /// <param name="missingMetadata">Only books that are missing at least one of these.</param>
    /// <param name="includeAllBooks">Whether to include books outside of the library.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The books.</returns>
    [McpServerTool(Name = "search_books", Title = "Search books", ReadOnly = true, OpenWorld = false)]
    [Description("Search or list books, and find books with missing metadata. Without a query, all books are listed by title.")]
    public async Task<McpPageDTO<McpBookDTO>> SearchBooks(
        ClaimsPrincipal user,
        [Description("Searches the title, description, series, authors, categories and tags. The best matches come first.")] string? query = null,
        [Description("Only return books that are missing at least one of these.")] MissingMetadataDTO[]? missingMetadata = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query);
        var sortBy = filter is null ? BookSortByDTO.Title : BookSortByDTO.Default;
        var books = await this.booksLogic.GetBooksAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks), missingMetadata);
        return ToPage(books, page, pageSize, Mapper.BookDtoToMcpBookDto);
    }

    /// <summary>
    /// Get the details of a book.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="bookId">The book id.</param>
    /// <returns>The book details.</returns>
    [McpServerTool(Name = "get_book", Title = "Get book details", ReadOnly = true, OpenWorld = false)]
    [Description("Get the details of a book, including its description and the rating and notes of the user.")]
    public async Task<McpBookDetailsDTO> GetBook(
        ClaimsPrincipal user,
        [Description("The id of the book.")] string bookId)
    {
        // without the profile, otherwise the book is added to the recently visited books
        var book = await this.booksLogic.GetBookByIdAsync(ParseId(bookId, nameof(bookId)))
            ?? throw new McpException($"There is no book with the id '{bookId}'.");
        return Mapper.BookDtoToMcpBookDetailsDto(book, GetProfileId(user));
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
    [McpServerTool(Name = "search_series", Title = "Search series", ReadOnly = true, OpenWorld = false)]
    [Description("Search or list series. Every book belongs to a series, a standalone book usually has its own one.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchSeries(
        ClaimsPrincipal user,
        [Description("The name to search for. Leave it out to list all series.")] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query);
        var sortBy = filter is null ? SeriesSortByDTO.Name : SeriesSortByDTO.Default;
        var series = await this.seriesLogic.GetSeriesAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(series, page, pageSize, ToItem);
    }

    /// <summary>
    /// List the books in a series.
    /// </summary>
    /// <param name="seriesId">The series id.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The books.</returns>
    [McpServerTool(Name = "list_series_books", Title = "List books in a series", ReadOnly = true, OpenWorld = false)]
    [Description("List the books in a series, ordered by volume.")]
    public async Task<McpPageDTO<McpBookDTO>> ListSeriesBooks(
        [Description("The id of the series.")] string seriesId,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var id = ParseId(seriesId, nameof(seriesId));
        var series = await this.seriesLogic.GetSeriesByIdAsync(id)
            ?? throw new McpException($"There is no series with the id '{seriesId}'.");
        var books = await this.seriesLogic.GetBooksBySeriesIdAsync(id, page, pageSize);
        return ToPage(books, page, pageSize, x => Mapper.BookDtoToMcpBookDto(x) with { SeriesName = series.Name });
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
    [McpServerTool(Name = "search_authors", Title = "Search authors", ReadOnly = true, OpenWorld = false)]
    [Description("Search or list authors. To find the books of an author, use search_books with the name.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchAuthors(
        ClaimsPrincipal user,
        [Description("The name to search for. Leave it out to list all authors.")] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query);
        var sortBy = filter is null ? AuthorSortByDTO.LastName : AuthorSortByDTO.Default;
        var authors = await this.authorsLogic.GetAuthorsAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(authors, page, pageSize, x => new McpItemDTO(x.Id, Mapper.AuthorDtoToName(x), x.TotalBooks));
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
    [McpServerTool(Name = "search_categories", Title = "Search categories", ReadOnly = true, OpenWorld = false)]
    [Description("Search or list categories. To find the books in a category, use search_books with the name.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchCategories(
        ClaimsPrincipal user,
        [Description("The name to search for. Leave it out to list all categories.")] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query);
        var sortBy = filter is null ? CategorySortByDTO.Name : CategorySortByDTO.Default;
        var categories = await this.categoriesLogic.GetCategoriesAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(categories, page, pageSize, x => new McpItemDTO(x.Id, x.Name, x.TotalBooks));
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
    [McpServerTool(Name = "search_tags", Title = "Search tags", ReadOnly = true, OpenWorld = false)]
    [Description("Search or list tags. To find the books with a tag, use search_books with the name.")]
    public async Task<McpPageDTO<McpItemDTO>> SearchTags(
        ClaimsPrincipal user,
        [Description("The name to search for. Leave it out to list all tags.")] string? query = null,
        [Description(AllBooksDescription)] bool includeAllBooks = false,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var filter = NormalizeQuery(query);
        var sortBy = filter is null ? TagSortByDTO.Name : TagSortByDTO.Default;
        var tags = await this.tagsLogic.GetTagsAsync(page, pageSize, sortBy, SortDirectionDTO.Asc, filter, GetLibrary(user, includeAllBooks));
        return ToPage(tags, page, pageSize, x => new McpItemDTO(x.Id, x.Name, x.TotalBooks));
    }

    /// <summary>
    /// List the shelves.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="seriesId">Only shelves with this series.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The shelves.</returns>
    [McpServerTool(Name = "list_shelves", Title = "List shelves", ReadOnly = true, OpenWorld = false)]
    [Description("List the shelves of the user, including the ones that others share with them. Users group whole series on shelves.")]
    public async Task<McpPageDTO<McpShelfDTO>> ListShelves(
        ClaimsPrincipal user,
        [Description("Only return shelves that contain the series with this id.")] string? seriesId = null,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        Guid? series = string.IsNullOrWhiteSpace(seriesId) ? null : ParseId(seriesId, nameof(seriesId));
        if (series is not null && await this.seriesLogic.GetSeriesByIdAsync(series.Value) is null)
        {
            throw new McpException($"There is no series with the id '{seriesId}'.");
        }

        var shelves = await this.shelvesLogic.GetShelvesAsync(GetProfileId(user), series);
        var result = new PagedResult<ShelfDTO>
        {
            Items = shelves.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            TotalCount = shelves.Count,
        };
        return ToPage(result, page, pageSize, x => new McpShelfDTO(x.Id, x.Name, x.Description, x.Owner.Username, x.TotalSeries));
    }

    /// <summary>
    /// List the series on a shelf.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The series.</returns>
    [McpServerTool(Name = "list_shelf_series", Title = "List series on a shelf", ReadOnly = true, OpenWorld = false)]
    [Description("List all series on a shelf in their order, even if they are not in the library of the user.")]
    public async Task<McpPageDTO<McpItemDTO>> ListShelfSeries(
        ClaimsPrincipal user,
        [Description("The id of the shelf.")] string shelfId,
        [Description(PageDescription)] int page = 1,
        [Description(PageSizeDescription)] int pageSize = DefaultPageSize)
    {
        ValidatePage(page, pageSize);

        var series = await this.shelvesLogic.GetSeriesAsync(ParseId(shelfId, nameof(shelfId)), GetProfileId(user), page, pageSize)
            ?? throw new McpException($"There is no shelf with the id '{shelfId}'.");
        return ToPage(series, page, pageSize, ToItem);
    }

    private static McpItemDTO ToItem(SeriesDTO series) => new(series.Id, series.Name, series.TotalBooks);

    private static Guid GetProfileId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(AccessTokenAuthenticationHandler.ProfileClaim)!);

    private static Guid? GetLibrary(ClaimsPrincipal user, bool includeAllBooks) => includeAllBooks ? null : GetProfileId(user);

    private static string? NormalizeQuery(string? query) => string.IsNullOrWhiteSpace(query) ? null : query.Trim();

    // the messages of these exceptions are shown to the assistant, other exceptions are hidden
    private static Guid ParseId(string id, string name) =>
        Guid.TryParse(id, out var result) ? result : throw new McpException($"'{name}' must be a valid id, but was '{id}'.");

    private static void ValidatePage(int page, int pageSize)
    {
        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new McpException($"'pageSize' must be between 1 and {MaxPageSize}.");
        }

        if (page is < 1 or > int.MaxValue / MaxPageSize)
        {
            throw new McpException($"'page' must be between 1 and {int.MaxValue / MaxPageSize}.");
        }
    }

    private static McpPageDTO<TResult> ToPage<T, TResult>(PagedResult<T> result, int page, int pageSize, Func<T, TResult> map) => new(
        result.Items.Select(map).ToList(),
        page,
        (int)Math.Ceiling(result.TotalCount / (double)pageSize),
        result.TotalCount);
}
