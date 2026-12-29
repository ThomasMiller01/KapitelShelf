// <copyright file="OrganizeTools.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp.Tools;

/// <summary>
/// The MCP tools to organize the library.
/// </summary>
/// <remarks>
/// Every tool that is not marked as read-only needs a token with read and write access, see <see cref="McpFilters"/>.
/// Deleting is separate, see <see cref="DeleteTools"/>.
/// </remarks>
/// <param name="organizer">The library organizer.</param>
/// <param name="booksLogic">The books logic.</param>
/// <param name="shelvesLogic">The shelves logic.</param>
[McpServerToolType]
public class OrganizeTools(LibraryOrganizer organizer, IBooksLogic booksLogic, IShelvesLogic shelvesLogic)
{
    /// <summary>
    /// The maximum number of books, series or other items that can be changed at once.
    /// </summary>
    public const int MaxItems = 100;

    private const string PreviewDescription = "Only return what would change, without saving it.";
    private const string DuplicateShelf = "The user already has a shelf with this name. Use list_shelves to find it.";

    private readonly LibraryOrganizer organizer = organizer;

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly IShelvesLogic shelvesLogic = shelvesLogic;

    /// <summary>
    /// Edit books.
    /// </summary>
    /// <param name="edits">The edits.</param>
    /// <param name="preview">Whether to only return what would change.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "edit_books", Title = "Edit books", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Edit the metadata of up to 100 books per call. Only the given fields change. Use one edit with many bookIds for the same change, or several edits for different changes. Series, authors, categories and tags are created if they do not exist, so reuse existing names. To combine two series, use merge_items instead, because it also updates the shelves.")]
    public Task<BookEditsResultDTO> EditBooks(
        [Description("The changes. All edits together can have up to 100 bookIds.")] BookEditDTO[] edits,
        [Description(PreviewDescription)] bool preview = false)
    {
        ArgumentNullException.ThrowIfNull(edits);

        ValidateCount(edits.Sum(x => x?.BookIds?.Count ?? 0), "bookIds");
        for (var i = 0; i < edits.Length; i++)
        {
            ValidateEdit(edits[i], $"edits[{i}]");
        }

        return this.booksLogic.EditBooksAsync(edits, preview);
    }

    /// <summary>
    /// Find duplicate series, authors, categories or tags.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="page">The page.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The groups of possible duplicates.</returns>
    [McpServerTool(Name = "find_duplicates", Title = "Find duplicate names", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Find series, authors, categories or tags in all of KapitelShelf whose names only differ in case, accents, spaces, punctuation or, for authors, the order of the names. It does not find typos, abbreviations, synonyms or translations such as 'Sci-Fi' and 'Science Fiction'. For these, compare the names from the search tools. Combine duplicates with merge_items.")]
    public async Task<McpPageDTO<McpDuplicatesDTO>> FindDuplicates(
        [Description("What to check.")] McpItemTypeDTO type,
        [Range(1, LibraryTools.MaxPage), Description(LibraryTools.PageDescription)] int page = 1,
        [Range(1, LibraryTools.MaxPageSize), Description(LibraryTools.PageSizeDescription)] int pageSize = LibraryTools.DefaultPageSize)
    {
        LibraryTools.ValidatePage(page, pageSize);

        var duplicates = await this.organizer.FindDuplicatesAsync(type);
        return LibraryTools.ToPage(LibraryTools.TakePage(duplicates, page, pageSize), page, pageSize, x => x);
    }

    /// <summary>
    /// Rename a series, author, category or tag.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="id">The id.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "rename_item", Title = "Rename series, author, category or tag", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Rename a series, author, category or tag for all its books. If the new name already exists, use merge_items.")]
    public Task<McpRenameResultDTO> RenameItem(
        [Description("What to rename.")] McpItemTypeDTO type,
        [Description("The id, from the search tool of this type.")] string id,
        [MaxLength(LibraryTools.MaxQueryLength), Description("The new name. For an author, the full name such as 'Frank Herbert'.")] string newName)
    {
        ValidateName(newName, nameof(newName));

        return this.organizer.RenameAsync(type, LibraryTools.ParseId(id, nameof(id)), newName.Trim());
    }

    /// <summary>
    /// Merge series, authors, categories or tags.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="targetId">The item to keep.</param>
    /// <param name="sourceIds">The items to merge into the target.</param>
    /// <param name="preview">Whether to only return what would change.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "merge_items", Title = "Merge series, authors, categories or tags", ReadOnly = false, Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Merge duplicate series, authors, categories or tags. All books of the sources get the target instead, then the sources are removed. No books are deleted. Merged series are replaced on shelves, but not on watchlists. This cannot be undone, so use a preview first.")]
    public Task<McpMergeResultDTO> MergeItems(
        [Description("What to merge.")] McpItemTypeDTO type,
        [Description("The id of the item to keep, with the best name.")] string targetId,
        [Description("The ids of the items that are merged into the target and removed.")] string[] sourceIds,
        [Description(PreviewDescription)] bool preview = false)
    {
        var target = LibraryTools.ParseId(targetId, nameof(targetId));
        var sources = LibraryTools.ParseIds(sourceIds, nameof(sourceIds));
        ValidateCount(sources.Count, nameof(sourceIds));
        if (sources.Contains(target))
        {
            throw new McpException("'sourceIds' must not contain the targetId, because the sources are removed.");
        }

        return this.organizer.MergeAsync(type, target, sources, preview);
    }

    /// <summary>
    /// Create a shelf.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="name">The name.</param>
    /// <param name="description">The description.</param>
    /// <returns>The shelf.</returns>
    [McpServerTool(Name = "create_shelf", Title = "Create shelf", ReadOnly = false, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Create an empty shelf that belongs to the user. Then fill it with edit_shelf_series.")]
    public async Task<McpShelfDTO> CreateShelf(
        ClaimsPrincipal user,
        [MaxLength(LibraryTools.MaxQueryLength), Description("The name. The user cannot have two own shelves with the same name.")] string name,
        [Description("What the shelf is for.")] string? description = null)
    {
        ValidateName(name, nameof(name));

        try
        {
            var shelf = await this.shelvesLogic.CreateShelfAsync(LibraryTools.GetProfileId(user), new CreateOrUpdateShelfDTO { Name = name, Description = description })
                ?? throw new McpException("The profile of the access token does not exist anymore.");
            return LibraryTools.ToShelf(shelf);
        }
        catch (InvalidOperationException ex) when (ex.Message == StaticConstants.DuplicateExceptionKey)
        {
            throw new McpException(DuplicateShelf, ex);
        }
    }

    /// <summary>
    /// Change the name or description of a shelf.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="name">The new name.</param>
    /// <param name="description">The new description.</param>
    /// <returns>The shelf.</returns>
    [McpServerTool(Name = "edit_shelf", Title = "Edit shelf details", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Change the name or description of a shelf that the user owns. Only the given fields change.")]
    public async Task<McpShelfDTO> EditShelf(
        ClaimsPrincipal user,
        [Description("The id of the shelf, from list_shelves.")] string shelfId,
        [MaxLength(LibraryTools.MaxQueryLength), Description("The new name.")] string? name = null,
        [Description("The new description.")] string? description = null)
    {
        if (name is not null)
        {
            ValidateName(name, nameof(name));
        }

        var id = LibraryTools.ParseId(shelfId, nameof(shelfId));
        var profileId = LibraryTools.GetProfileId(user);
        var shelf = await this.shelvesLogic.GetShelfByIdAsync(id, profileId) ?? throw LibraryTools.UnknownShelf(shelfId);

        try
        {
            var details = new CreateOrUpdateShelfDTO { Name = name ?? shelf.Name, Description = description ?? shelf.Description };
            var updated = await this.shelvesLogic.UpdateShelfAsync(id, profileId, details) ?? throw LibraryTools.UnknownShelf(shelfId);
            return LibraryTools.ToShelf(updated);
        }
        catch (InvalidOperationException ex) when (ex.Message == StaticConstants.DuplicateExceptionKey)
        {
            throw new McpException(DuplicateShelf, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new McpException($"Only the owner '{shelf.Owner.Username}' can change the name and description of this shelf.", ex);
        }
    }

    /// <summary>
    /// Add and remove series on a shelf.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="addSeriesIds">The series to add.</param>
    /// <param name="removeSeriesIds">The series to remove.</param>
    /// <param name="preview">Whether to only return what would change.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "edit_shelf_series", Title = "Add or remove series on a shelf", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Add series to a shelf, or remove them from it, up to 100 per call. Shelves contain whole series, so to add books, pass their seriesId. New series are added at the end, in the given order. Removed series stay in KapitelShelf.")]
    public async Task<McpShelfEditResultDTO> EditShelfSeries(
        ClaimsPrincipal user,
        [Description("The id of the shelf, from list_shelves or create_shelf.")] string shelfId,
        [Description("The ids of the series to add.")] string[]? addSeriesIds = null,
        [Description("The ids of the series to remove from the shelf.")] string[]? removeSeriesIds = null,
        [Description(PreviewDescription)] bool preview = false)
    {
        var id = LibraryTools.ParseId(shelfId, nameof(shelfId));
        var add = LibraryTools.ParseIds(addSeriesIds, nameof(addSeriesIds));
        var remove = LibraryTools.ParseIds(removeSeriesIds, nameof(removeSeriesIds));
        ValidateCount(add.Count + remove.Count, "addSeriesIds and removeSeriesIds");
        if (add.Intersect(remove).Any())
        {
            throw new McpException("The same series cannot be added and removed in one call.");
        }

        var changes = await this.shelvesLogic.ChangeSeriesAsync(id, LibraryTools.GetProfileId(user), add, remove, preview)
            ?? throw LibraryTools.UnknownShelf(shelfId);
        return new McpShelfEditResultDTO(
            preview,
            changes.Added,
            changes.Removed,
            changes.Unchanged,
            changes.Unknown.Select(x => new McpFailedItemDTO(x.ToString(), "There is no series with this id.")).ToList());
    }

    internal static void ValidateCount(int count, string name)
    {
        if (count is < 1 or > MaxItems)
        {
            throw new McpException($"There must be between 1 and {MaxItems} ids in {name}, but there were {count}. Nothing was changed.");
        }
    }

    private static void ValidateEdit(BookEditDTO? edit, string name)
    {
        if (edit?.BookIds is not { Count: > 0 })
        {
            throw new McpException($"'{name}.bookIds' must contain at least one id.");
        }

        if (edit.BookIds.Distinct().Count() > 1 && (edit.Title ?? edit.Description ?? (object?)edit.SeriesNumber) is not null)
        {
            throw new McpException($"'{name}' has several bookIds, but title, description and seriesNumber can only be set for a single book. Use one edit per book.");
        }

        ValidateText(edit.Title, $"{name}.title");
        ValidateText(edit.Description, $"{name}.description");
        ValidateOptionalName(edit.SeriesName, $"{name}.seriesName");
        ValidateNames(edit.Authors, $"{name}.authors");
        ValidateNames(edit.AddTags, $"{name}.addTags");
        ValidateNames(edit.RemoveTags, $"{name}.removeTags");
        ValidateNames(edit.AddCategories, $"{name}.addCategories");
        ValidateNames(edit.RemoveCategories, $"{name}.removeCategories");

        // an empty list could also mean that nothing should change
        if (edit.Authors is { Count: 0 })
        {
            throw new McpException($"'{name}.authors' must contain at least one author. Leave it out to keep the authors.");
        }

        if (edit.SeriesNumber < 0 || edit.PageCount < 1)
        {
            throw new McpException($"'{name}.seriesNumber' must be at least 0, and '{name}.pageCount' at least 1. Leave them out to keep the value.");
        }

        if (HasOverlap(edit.AddTags, edit.RemoveTags) || HasOverlap(edit.AddCategories, edit.RemoveCategories))
        {
            throw new McpException($"'{name}' adds and removes the same name.");
        }
    }

    private static bool HasOverlap(IReadOnlyList<string>? first, IReadOnlyList<string>? second) =>
        (first ?? []).Select(x => x.Trim()).Intersect((second ?? []).Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase).Any();

    private static void ValidateNames(IReadOnlyList<string>? values, string name)
    {
        foreach (var value in values ?? [])
        {
            ValidateName(value, name);
        }
    }

    private static void ValidateOptionalName(string? value, string name)
    {
        if (value is not null)
        {
            ValidateName(value, name);
        }
    }

    private static void ValidateName(string? value, string name)
    {
        ValidateText(value ?? string.Empty, name);
        if (value!.Length > LibraryTools.MaxQueryLength)
        {
            throw new McpException($"'{name}' must not be longer than {LibraryTools.MaxQueryLength} characters.");
        }
    }

    private static void ValidateText(string? value, string name)
    {
        if (value is not null && string.IsNullOrWhiteSpace(value))
        {
            throw new McpException($"'{name}' must not be empty. Leave it out to keep the value.");
        }
    }
}
