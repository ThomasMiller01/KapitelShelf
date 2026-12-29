// <copyright file="TagsLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.Extensions.Query;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="TagsLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="mapper">The mapper.</param>
public class TagsLogic(IDbContextFactory<KapitelShelfDBContext> dbContextFactory, Mapper mapper) : ITagsLogic
{
    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

#pragma warning disable IDE0052 // Remove unread private members
    private readonly Mapper mapper = mapper;
#pragma warning restore IDE0052 // Remove unread private members

    /// <inheritdoc/>
    public async Task<PagedResult<TagDTO>> GetTagsAsync(int page, int pageSize, TagSortByDTO sortBy, SortDirectionDTO sortDir, string? filter, Guid? libraryUserId = null)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var query = context.Tags
            .AsNoTracking()

            // only include the books in the library
            .Include(x => x.Books.Where(b => libraryUserId == null || b.Book.Series!.Libraries.Any(l => l.UserId == libraryUserId)))
            .InLibrary(libraryUserId)

            // apply filter if it is set
            .FilterByTagQuery(filter)
            .SortByTagQuery(filter);

        // apply sorting, if no filter is specified
        // or if a specific sorting is requested
        if (filter is null || sortBy != TagSortByDTO.Default)
        {
            query = query.ApplySorting(sortBy, sortDir, libraryUserId);
        }

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)

            .Select(x => this.mapper.TagModelToTagDto(x))
            .ToListAsync();

        var totalCount = await query.CountAsync();

        return new PagedResult<TagDTO>
        {
            Items = items,
            TotalCount = totalCount,
        };
    }

    /// <inheritdoc/>
    public async Task DeleteTagsAsync(List<Guid> tagIdsToDelete)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        await context.Tags
            .Where(x => tagIdsToDelete.Contains(x.Id))
            .ExecuteDeleteAsync();
    }

    /// <inheritdoc/>
    public async Task<List<string>> AutocompleteAsync(string? partialTagName)
    {
        if (string.IsNullOrWhiteSpace(partialTagName))
        {
            return [];
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Tags
            .AsNoTracking()
            .FilterByTagQuery(partialTagName)
            .SortByTagQuery(partialTagName)
            .Take(5)
            .Select(x => x.Name)
            .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<TagDTO?> UpdateTagAsync(Guid tagId, TagDTO tagDto)
    {
        if (tagDto is null)
        {
            return null;
        }

        // check for duplicate tags
        var duplicates = await this.GetDuplicatesAsync(tagDto.Name);
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException(StaticConstants.DuplicateExceptionKey);
        }

        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        var tag = await context.Tags
            .FirstOrDefaultAsync(b => b.Id == tagId);

        if (tag is null)
        {
            return null;
        }

        // patch tag root scalars
        context.Entry(tag).CurrentValues.SetValues(new
        {
            tagDto.Name,
            UpdatedAt = DateTime.UtcNow,
        });

        // commit
        await context.SaveChangesAsync();

        return this.mapper.TagModelToTagDto(tag);
    }

    /// <inheritdoc/>
    public async Task MergeTags(Guid targetTagId, List<Guid> sourceTagIds)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var targetTag = await context.Tags.FirstOrDefaultAsync(x => x.Id == targetTagId);
        if (targetTag is null)
        {
            throw new ArgumentException("Unknown target tag id.");
        }

        var sourceIds = await context.Tags
            .Where(x => sourceTagIds.Contains(x.Id) && x.Id != targetTagId)
            .Select(x => x.Id)
            .ToListAsync();

        if (sourceIds.Count == 0)
        {
            throw new ArgumentException("Unknown source tag ids.");
        }

        var sourceTags = await context.BookTags
            .Include(x => x.Book)
            .Where(x => sourceIds.Contains(x.TagId))
            .ToListAsync();

        // a book can only have the target tag once
        var booksWithTarget = await context.BookTags
            .Where(x => x.TagId == targetTagId)
            .Select(x => x.BookId)
            .ToHashSetAsync();

        foreach (var tag in sourceTags)
        {
            if (booksWithTarget.Add(tag.BookId))
            {
                context.BookTags.Add(new BookTagModel
                {
                    BookId = tag.BookId,
                    TagId = targetTagId,
                });
            }

            tag.Book.UpdatedAt = DateTime.UtcNow;
        }

        targetTag.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        // delete source tags
        await this.DeleteTagsAsync(sourceIds);
    }

    internal async Task<IList<TagModel>> GetDuplicatesAsync(string name)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Tags
            .AsNoTracking()
            .Where(x => x.Name == name)
            .ToListAsync();
    }
}
