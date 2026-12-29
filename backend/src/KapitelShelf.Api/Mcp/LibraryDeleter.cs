// <copyright file="LibraryDeleter.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Cryptography;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ModelContextProtocol;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// Deletes data for an AI assistant, but only what was confirmed before.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="booksLogic">The books logic.</param>
/// <param name="seriesLogic">The series logic.</param>
/// <param name="authorsLogic">The authors logic.</param>
/// <param name="categoriesLogic">The categories logic.</param>
/// <param name="tagsLogic">The tags logic.</param>
/// <param name="shelvesLogic">The shelves logic.</param>
/// <param name="cache">The cache for deletions that wait for a confirmation.</param>
public class LibraryDeleter(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    IBooksLogic booksLogic,
    ISeriesLogic seriesLogic,
    IAuthorsLogic authorsLogic,
    ICategoriesLogic categoriesLogic,
    ITagsLogic tagsLogic,
    IShelvesLogic shelvesLogic,
    IMemoryCache cache)
{
    private static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromMinutes(10);

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly ISeriesLogic seriesLogic = seriesLogic;

    private readonly IAuthorsLogic authorsLogic = authorsLogic;

    private readonly ICategoriesLogic categoriesLogic = categoriesLogic;

    private readonly ITagsLogic tagsLogic = tagsLogic;

    private readonly IShelvesLogic shelvesLogic = shelvesLogic;

    private readonly IMemoryCache cache = cache;

    /// <summary>
    /// Find out what a deletion would delete.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="ids">The ids.</param>
    /// <param name="profileId">The profile that deletes the items.</param>
    /// <returns>The deletion.</returns>
    /// <exception cref="McpException">At least one item cannot be deleted.</exception>
    public async Task<Deletion> PrepareAsync(McpDeleteTypeDTO type, IReadOnlyCollection<Guid> ids, Guid profileId)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        var query = type switch
        {
            McpDeleteTypeDTO.Book => context.Books.Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, Name = x.Title }),
            McpDeleteTypeDTO.Series => context.Series.Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name }),
            McpDeleteTypeDTO.Author => context.Authors.Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, Name = (x.FirstName + " " + x.LastName).Trim() }),
            McpDeleteTypeDTO.Category => context.Categories.Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name }),
            McpDeleteTypeDTO.Tag => context.Tags.Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Name }),

            // only the owner can delete a shelf
            _ => context.Shelves.Where(x => ids.Contains(x.Id) && x.OwnerId == profileId).Select(x => new { x.Id, x.Name }),
        };
        var items = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();

        var unknown = ids.Except(items.Select(x => x.Id)).ToList();
        if (unknown.Count > 0)
        {
            var owned = type == McpDeleteTypeDTO.Shelf ? " that belongs to the user" : string.Empty;
            throw new McpException($"There is no {type}{owned} with the id: {string.Join(", ", unknown)}. Nothing was deleted.");
        }

        var books = type switch
        {
            McpDeleteTypeDTO.Book => items.Select(x => x.Id).ToHashSet(),
            McpDeleteTypeDTO.Series => await context.Books.Where(x => ids.Contains(x.SeriesId)).Select(x => x.Id).ToHashSetAsync(),
            _ => [],
        };
        return new Deletion(type, items.Select(x => x.Id).ToHashSet(), items.Select(x => x.Name).ToList(), books);
    }

    /// <summary>
    /// Remember a deletion until it is confirmed.
    /// </summary>
    /// <param name="deletion">The deletion.</param>
    /// <param name="tokenId">The access token.</param>
    /// <param name="inDialog">Whether the client asks the user in a dialog.</param>
    /// <returns>The code to confirm the deletion.</returns>
    public string RequestConfirmation(Deletion deletion, string tokenId, bool inDialog)
    {
        var code = RandomNumberGenerator.GetHexString(10, lowercase: true);
        this.cache.Set(GetCacheKey(tokenId, inDialog, code), deletion, ConfirmationLifetime);
        return code;
    }

    /// <summary>
    /// Check whether exactly this deletion was requested before. A code only works once.
    /// </summary>
    /// <param name="deletion">The deletion.</param>
    /// <param name="tokenId">The access token.</param>
    /// <param name="inDialog">Whether the client asked the user in a dialog.</param>
    /// <param name="code">The code.</param>
    /// <returns>True if the code is valid, and nothing changed since then.</returns>
    public bool IsConfirmed(Deletion deletion, string tokenId, bool inDialog, string code)
    {
        ArgumentNullException.ThrowIfNull(deletion);

        var key = GetCacheKey(tokenId, inDialog, code);
        if (!this.cache.TryGetValue(key, out Deletion? requested) || requested is null)
        {
            return false;
        }

        this.cache.Remove(key);
        return requested.Type == deletion.Type
            && requested.Ids.SetEquals(deletion.Ids)
            && requested.Names.SequenceEqual(deletion.Names)
            && requested.BookIds.SetEquals(deletion.BookIds);
    }

    /// <summary>
    /// Delete the items. Must only be called after the user confirmed it.
    /// </summary>
    /// <param name="deletion">The deletion.</param>
    /// <param name="profileId">The profile that deletes the items.</param>
    /// <returns>A task.</returns>
    public async Task DeleteAsync(Deletion deletion, Guid profileId)
    {
        ArgumentNullException.ThrowIfNull(deletion);

        var ids = deletion.Ids.ToList();
        switch (deletion.Type)
        {
            case McpDeleteTypeDTO.Book:
                await this.booksLogic.DeleteBooksAsync(ids);
                break;
            case McpDeleteTypeDTO.Series:
                await this.seriesLogic.DeleteSeriesAsync(ids);
                break;
            case McpDeleteTypeDTO.Author:
                await this.authorsLogic.DeleteAuthorsAsync(ids);
                break;
            case McpDeleteTypeDTO.Category:
                await this.categoriesLogic.DeleteCategoriesAsync(ids);
                break;
            case McpDeleteTypeDTO.Tag:
                await this.tagsLogic.DeleteTagsAsync(ids);
                break;
            case McpDeleteTypeDTO.Shelf:
                foreach (var id in ids)
                {
                    await this.shelvesLogic.DeleteShelfAsync(id, profileId);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(deletion));
        }
    }

    private static string GetCacheKey(string tokenId, bool inDialog, string code) => $"mcp-delete:{tokenId}:{inDialog}:{code}";

    /// <summary>
    /// What is deleted.
    /// </summary>
    /// <param name="Type">The type.</param>
    /// <param name="Ids">The ids of the items.</param>
    /// <param name="Names">The names of the items.</param>
    /// <param name="BookIds">All books that are deleted, including the ones in deleted series.</param>
    public record Deletion(McpDeleteTypeDTO Type, IReadOnlySet<Guid> Ids, IReadOnlyList<string> Names, IReadOnlySet<Guid> BookIds);
}
