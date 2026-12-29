// <copyright file="LibraryOrganizer.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using System.Text;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions.Query;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// Renames, merges and compares series, authors, categories and tags in the same way for an AI assistant.
/// The changes themselves are done by the logic of each type.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="seriesLogic">The series logic.</param>
/// <param name="authorsLogic">The authors logic.</param>
/// <param name="categoriesLogic">The categories logic.</param>
/// <param name="tagsLogic">The tags logic.</param>
public class LibraryOrganizer(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    ISeriesLogic seriesLogic,
    IAuthorsLogic authorsLogic,
    ICategoriesLogic categoriesLogic,
    ITagsLogic tagsLogic)
{
    private const int MaxExampleTitles = 20;

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly ISeriesLogic seriesLogic = seriesLogic;

    private readonly IAuthorsLogic authorsLogic = authorsLogic;

    private readonly ICategoriesLogic categoriesLogic = categoriesLogic;

    private readonly ITagsLogic tagsLogic = tagsLogic;

    /// <summary>
    /// Rename a series, author, category or tag.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="id">The id.</param>
    /// <param name="newName">The new name.</param>
    /// <returns>The result.</returns>
    public async Task<McpRenameResultDTO> RenameAsync(McpItemTypeDTO type, Guid id, string newName)
    {
        ArgumentNullException.ThrowIfNull(newName);

        McpItemDTO item;
        await using (var context = await this.dbContextFactory.CreateDbContextAsync())
        {
            item = await QueryItems(context, type, [id]).SingleOrDefaultAsync() ?? throw UnknownItems(type, [id]);

            var other = await FindItemByNameAsync(context, type, id, newName);
            if (other is not null)
            {
                throw new McpException($"'{other.Name}' already exists with the id '{other.Id}'. Use merge_items to combine them.");
            }
        }

        if (item.Name != newName)
        {
            await this.SaveNameAsync(type, id, newName);
        }

        return new McpRenameResultDTO(id, item.Name, newName, item.TotalBooks ?? 0);
    }

    /// <summary>
    /// Merge series, authors, categories or tags.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="targetId">The item to keep.</param>
    /// <param name="sourceIds">The items to merge into the target.</param>
    /// <param name="preview">Whether to only return what would change.</param>
    /// <returns>The result.</returns>
    public async Task<McpMergeResultDTO> MergeAsync(McpItemTypeDTO type, Guid targetId, List<Guid> sourceIds, bool preview)
    {
        ArgumentNullException.ThrowIfNull(sourceIds);

        McpMergeResultDTO result;
        await using (var context = await this.dbContextFactory.CreateDbContextAsync())
        {
            var items = await QueryItems(context, type, [targetId, .. sourceIds]).ToListAsync();
            var unknown = sourceIds.Prepend(targetId).Except(items.Select(x => x.Id!.Value)).ToList();
            if (unknown.Count > 0)
            {
                throw UnknownItems(type, unknown);
            }

            var changedBooks = QueryBooks(context, type, sourceIds);
            var target = items.Single(x => x.Id == targetId) with
            {
                TotalBooks = await QueryBooks(context, type, [targetId, .. sourceIds]).CountAsync(),
            };
            result = new McpMergeResultDTO(
                preview,
                target,
                items.Where(x => x.Id != targetId).OrderBy(x => x.Name, StringComparer.Ordinal).ToList(),
                await changedBooks.CountAsync(),
                await changedBooks.OrderBy(x => x.Title).Select(x => x.Title).Take(MaxExampleTitles).ToListAsync());
        }

        if (!preview)
        {
            await (type switch
            {
                McpItemTypeDTO.Series => this.seriesLogic.MergeSeries(targetId, sourceIds),
                McpItemTypeDTO.Author => this.authorsLogic.MergeAuthors(targetId, sourceIds),
                McpItemTypeDTO.Category => this.categoriesLogic.MergeCategories(targetId, sourceIds),
                _ => this.tagsLogic.MergeTags(targetId, sourceIds),
            });
        }

        return result;
    }

    /// <summary>
    /// Find items whose names only differ in case, accents, spaces or punctuation.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The groups of items.</returns>
    public async Task<List<McpDuplicatesDTO>> FindDuplicatesAsync(McpItemTypeDTO type)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        var items = await QueryItems(context, type, null).ToListAsync();
        return items
            .GroupBy(x => GetComparisonKey(type, x.Name))
            .Where(x => x.Key.Length > 0 && x.Count() > 1)
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new McpDuplicatesDTO(x.OrderByDescending(i => i.TotalBooks).ThenBy(i => i.Name, StringComparer.Ordinal).ToList()))
            .ToList();
    }

    private static string GetComparisonKey(McpItemTypeDTO type, string name)
    {
        // "é" becomes "e" and an accent
        var normalized = new StringBuilder();
        foreach (var character in name.Replace("&", " and ").Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(character))
            {
                normalized.Append(char.ToLowerInvariant(character));
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                normalized.Append(' ');
            }
        }

        // authors can be written as "Tolkien, J.R.R.", other names as "Lit RPG" and "LitRPG"
        var words = normalized.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return type == McpItemTypeDTO.Author ? string.Join(' ', words.Order(StringComparer.Ordinal)) : string.Concat(words);
    }

    private static McpException UnknownItems(McpItemTypeDTO type, IEnumerable<Guid> ids)
    {
        var tool = type switch
        {
            McpItemTypeDTO.Series => "search_series",
            McpItemTypeDTO.Author => "search_authors",
            McpItemTypeDTO.Category => "search_categories",
            _ => "search_tags",
        };
        return new McpException($"There is no {type} with the id: {string.Join(", ", ids)}. Use {tool} to find the id. Nothing was changed.");
    }

    private static IQueryable<McpItemDTO> QueryItems(KapitelShelfDBContext context, McpItemTypeDTO type, List<Guid>? ids) => type switch
    {
        McpItemTypeDTO.Series => context.Series
            .Where(x => ids == null || ids.Contains(x.Id))
            .Select(x => new McpItemDTO(x.Name, x.Books.Count, x.Id)),
        McpItemTypeDTO.Author => context.Authors
            .Where(x => ids == null || ids.Contains(x.Id))
            .Select(x => new McpItemDTO((x.FirstName + " " + x.LastName).Trim(), x.Books.Count, x.Id)),
        McpItemTypeDTO.Category => context.Categories
            .Where(x => ids == null || ids.Contains(x.Id))
            .Select(x => new McpItemDTO(x.Name, x.Books.Count, x.Id)),
        _ => context.Tags
            .Where(x => ids == null || ids.Contains(x.Id))
            .Select(x => new McpItemDTO(x.Name, x.Books.Count, x.Id)),
    };

    private static IQueryable<BookModel> QueryBooks(KapitelShelfDBContext context, McpItemTypeDTO type, List<Guid> ids) => type switch
    {
        McpItemTypeDTO.Series => context.Books.Where(x => ids.Contains(x.SeriesId)),
        McpItemTypeDTO.Author => context.Books.Where(x => x.Authors.Any(a => ids.Contains(a.AuthorId))),
        McpItemTypeDTO.Category => context.Books.Where(x => x.Categories.Any(c => ids.Contains(c.CategoryId))),
        _ => context.Books.Where(x => x.Tags.Any(t => ids.Contains(t.TagId))),
    };

    private static async Task<McpItemDTO?> FindItemByNameAsync(KapitelShelfDBContext context, McpItemTypeDTO type, Guid ownId, string name)
    {
        var ids = type switch
        {
            McpItemTypeDTO.Series => context.Series.FilterByExactName(name).Select(x => x.Id),
            McpItemTypeDTO.Author => context.Authors.FilterByExactName(name).Select(x => x.Id),
            McpItemTypeDTO.Category => context.Categories.FilterByExactName(name).Select(x => x.Id),
            _ => context.Tags.FilterByExactName(name).Select(x => x.Id),
        };

        var others = await ids.Where(x => x != ownId).ToListAsync();
        return others.Count == 0 ? null : await QueryItems(context, type, others).FirstOrDefaultAsync();
    }

    private async Task SaveNameAsync(McpItemTypeDTO type, Guid id, string name)
    {
        switch (type)
        {
            case McpItemTypeDTO.Series:
                // also contains the rating, which would be reset otherwise
                var series = await this.seriesLogic.GetSeriesByIdAsync(id) ?? throw UnknownItems(type, [id]);
                series.Name = name;
                await this.seriesLogic.UpdateSeriesAsync(id, series);
                break;
            case McpItemTypeDTO.Author:
                var (firstName, lastName) = Mapper.SplitName(name);
                await this.authorsLogic.UpdateAuthorAsync(id, new AuthorDTO { FirstName = firstName, LastName = lastName });
                break;
            case McpItemTypeDTO.Category:
                await this.categoriesLogic.UpdateCategoryAsync(id, new CategoryDTO { Name = name });
                break;
            default:
                await this.tagsLogic.UpdateTagAsync(id, new TagDTO { Name = name });
                break;
        }
    }
}
