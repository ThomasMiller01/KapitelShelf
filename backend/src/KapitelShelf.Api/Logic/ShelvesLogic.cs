// <copyright file="ShelvesLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.Shelves;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="ShelvesLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="mapper">The mapper.</param>
/// <param name="notifications">User notifications.</param>
public class ShelvesLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    Mapper mapper,
    INotificationsLogic notifications) : IShelvesLogic
{
    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly Mapper mapper = mapper;

    private readonly INotificationsLogic notifications = notifications;

    /// <inheritdoc/>
    public async Task<List<ShelfDTO>> GetShelvesAsync(Guid userId, Guid? seriesId = null)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var query = AccessibleShelvesQuery(context, userId);
        if (seriesId is not null)
        {
            query = query.Where(x => x.Series.Any(s => s.SeriesId == seriesId));
        }

        return await this.LoadShelfDtosAsync(query);
    }

    /// <inheritdoc/>
    public async Task<ShelfDTO?> GetShelfByIdAsync(Guid shelfId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var shelves = await this.LoadShelfDtosAsync(AccessibleShelvesQuery(context, userId).Where(x => x.Id == shelfId));
        return shelves.FirstOrDefault();
    }

    /// <inheritdoc/>
    public async Task<ShelfDTO?> CreateShelfAsync(Guid userId, CreateOrUpdateShelfDTO shelf)
    {
        ArgumentNullException.ThrowIfNull(shelf);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        if (!await context.Profiles.AnyAsync(x => x.Id == userId))
        {
            return null;
        }

        var shelfModel = new ShelfModel { OwnerId = userId };
        await SetDetailsAsync(context, shelfModel, shelf);

        context.Shelves.Add(shelfModel);
        await context.SaveChangesAsync();

        return await this.GetShelfByIdAsync(shelfModel.Id, userId);
    }

    /// <inheritdoc/>
    public async Task<ShelfDTO?> UpdateShelfAsync(Guid shelfId, Guid userId, CreateOrUpdateShelfDTO shelf)
    {
        ArgumentNullException.ThrowIfNull(shelf);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var shelfModel = await AccessibleShelvesQuery(context, userId).FirstOrDefaultAsync(x => x.Id == shelfId);
        if (shelfModel is null)
        {
            return null;
        }

        ThrowIfNotOwner(shelfModel, userId);

        await SetDetailsAsync(context, shelfModel, shelf);
        await context.SaveChangesAsync();

        return await this.GetShelfByIdAsync(shelfId, userId);
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteShelfAsync(Guid shelfId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var shelf = await AccessibleShelvesQuery(context, userId).FirstOrDefaultAsync(x => x.Id == shelfId);
        if (shelf is null)
        {
            return false;
        }

        ThrowIfNotOwner(shelf, userId);

        context.Shelves.Remove(shelf);
        await context.SaveChangesAsync();

        return true;
    }

    /// <inheritdoc/>
    public async Task<PagedResult<SeriesDTO>?> GetSeriesAsync(Guid shelfId, Guid userId, int page, int pageSize)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();
        context.ChangeTracker.LazyLoadingEnabled = false;

        if (!await AccessibleShelvesQuery(context, userId).AnyAsync(x => x.Id == shelfId))
        {
            return null;
        }

        var query = context.ShelfSeries
            .AsNoTracking()

            .Include(x => x.Series)
                .ThenInclude(x => x.Books)
                    .ThenInclude(x => x.Authors)
                        .ThenInclude(x => x.Author)
            .Include(x => x.Series)
                .ThenInclude(x => x.Books)
                    .ThenInclude(x => x.Cover)
            .Include(x => x.Series)
                .ThenInclude(x => x.Books)
                    .ThenInclude(x => x.UserMetadata)
                        .ThenInclude(x => x.User)
            .AsSingleQuery()

            .Where(x => x.ShelfId == shelfId);

        var items = await query
            .OrderBy(x => x.Position)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)

            .Select(x => this.mapper.SeriesModelToSeriesDto(x.Series))
            .ToListAsync();

        var totalCount = await query.CountAsync();

        return new PagedResult<SeriesDTO>
        {
            Items = items,
            TotalCount = totalCount,
        };
    }

    /// <inheritdoc/>
    public async Task<bool> AddSeriesAsync(Guid shelfId, Guid userId, Guid seriesId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();
        using var transaction = await context.Database.BeginTransactionAsync();

        if (!await LockShelfAsync(context, shelfId, userId) || !await context.Series.AnyAsync(x => x.Id == seriesId))
        {
            return false;
        }

        var shelfSeries = context.ShelfSeries.Where(x => x.ShelfId == shelfId);
        if (await shelfSeries.AnyAsync(x => x.SeriesId == seriesId))
        {
            return true;
        }

        var lastPosition = await shelfSeries.MaxAsync(x => (int?)x.Position) ?? -1;
        context.ShelfSeries.Add(new ShelfSeriesModel
        {
            ShelfId = shelfId,
            SeriesId = seriesId,
            Position = lastPosition + 1,
        });

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }

    /// <inheritdoc/>
    public async Task<ShelfSeriesChangesDTO?> ChangeSeriesAsync(Guid shelfId, Guid userId, IReadOnlyCollection<Guid> addSeriesIds, IReadOnlyCollection<Guid> removeSeriesIds, bool preview = false)
    {
        ArgumentNullException.ThrowIfNull(addSeriesIds);
        ArgumentNullException.ThrowIfNull(removeSeriesIds);

        using var context = await this.dbContextFactory.CreateDbContextAsync();
        using var transaction = await context.Database.BeginTransactionAsync();

        if (!await LockShelfAsync(context, shelfId, userId))
        {
            return null;
        }

        var seriesIds = addSeriesIds.Union(removeSeriesIds).ToList();
        var names = await context.Series
            .Where(x => seriesIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);
        var shelfSeries = await context.ShelfSeries
            .Where(x => x.ShelfId == shelfId)
            .ToDictionaryAsync(x => x.SeriesId);

        var added = addSeriesIds.Distinct().Where(x => names.ContainsKey(x) && !shelfSeries.ContainsKey(x)).ToList();
        var removed = removeSeriesIds.Distinct().Where(shelfSeries.ContainsKey).ToList();
        var changes = new ShelfSeriesChangesDTO(
            added.Select(x => names[x]).ToList(),
            removed.Select(x => names[x]).ToList(),
            seriesIds.Except(added).Except(removed).Where(names.ContainsKey).Select(x => names[x]).ToList(),
            seriesIds.Where(x => !names.ContainsKey(x)).ToList());
        if (preview)
        {
            return changes;
        }

        var lastPosition = shelfSeries.Values.Max(x => (int?)x.Position) ?? -1;
        context.ShelfSeries.RemoveRange(removed.Select(x => shelfSeries[x]));
        context.ShelfSeries.AddRange(added.Select((x, index) => new ShelfSeriesModel
        {
            ShelfId = shelfId,
            SeriesId = x,
            Position = lastPosition + 1 + index,
        }));

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return changes;
    }

    /// <inheritdoc/>
    public async Task<bool> RemoveSeriesAsync(Guid shelfId, Guid userId, Guid seriesId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        if (!await AccessibleShelvesQuery(context, userId).AnyAsync(x => x.Id == shelfId))
        {
            return false;
        }

        await context.ShelfSeries
            .Where(x => x.ShelfId == shelfId && x.SeriesId == seriesId)
            .ExecuteDeleteAsync();

        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> MoveSeriesAsync(Guid shelfId, Guid userId, Guid seriesId, int position)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();
        using var transaction = await context.Database.BeginTransactionAsync();

        if (!await LockShelfAsync(context, shelfId, userId))
        {
            return false;
        }

        var shelfSeries = await context.ShelfSeries
            .Where(x => x.ShelfId == shelfId)
            .OrderBy(x => x.Position)
            .ToListAsync();

        var series = shelfSeries.Find(x => x.SeriesId == seriesId);
        if (series is null)
        {
            return false;
        }

        shelfSeries.Remove(series);
        shelfSeries.Insert(Math.Clamp(position, 0, shelfSeries.Count), series);

        for (var i = 0; i < shelfSeries.Count; i++)
        {
            shelfSeries[i].Position = i;
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> AddMemberAsync(Guid shelfId, Guid userId, Guid memberId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var shelf = await AccessibleShelvesQuery(context, userId)
            .Include(x => x.Owner)
            .Include(x => x.Members)
            .AsSingleQuery()
            .FirstOrDefaultAsync(x => x.Id == shelfId);
        if (shelf is null)
        {
            return false;
        }

        ThrowIfNotOwner(shelf, userId);

        if (!await context.Profiles.AnyAsync(x => x.Id == memberId))
        {
            return false;
        }

        if (memberId == shelf.OwnerId || shelf.Members.Any(x => x.UserId == memberId))
        {
            return true;
        }

        context.ShelfMembers.Add(new ShelfMemberModel { ShelfId = shelfId, UserId = memberId });
        await context.SaveChangesAsync();

        // grouped notifications would hide the link to the shelf
        await this.notifications.AddNotification(
            "ShelfShared",
            titleArgs: [shelf.Name],
            messageArgs: [shelf.Owner.Username, shelf.Name],
            type: NotificationTypeDto.Info,
            severity: NotificationSeverityDto.Low,
            source: "Shelves",
            userId: memberId,
            disableAutoGrouping: true,
            link: $"/library/shelves/{shelfId}");

        return true;
    }

    /// <inheritdoc/>
    public async Task<bool> RemoveMemberAsync(Guid shelfId, Guid userId, Guid memberId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var shelf = await AccessibleShelvesQuery(context, userId).FirstOrDefaultAsync(x => x.Id == shelfId);
        if (shelf is null)
        {
            return false;
        }

        // members can leave
        if (memberId != userId)
        {
            ThrowIfNotOwner(shelf, userId);
        }

        await context.ShelfMembers
            .Where(x => x.ShelfId == shelfId && x.UserId == memberId)
            .ExecuteDeleteAsync();

        return true;
    }

    private static IQueryable<ShelfModel> AccessibleShelvesQuery(KapitelShelfDBContext context, Guid userId) =>
        context.Shelves.Where(x => x.OwnerId == userId || x.Members.Any(m => m.UserId == userId));

    private static void ThrowIfNotOwner(ShelfModel shelf, Guid userId)
    {
        if (shelf.OwnerId != userId)
        {
            throw new UnauthorizedAccessException("Only the owner of the shelf can do this.");
        }
    }

    private static async Task SetDetailsAsync(KapitelShelfDBContext context, ShelfModel shelf, CreateOrUpdateShelfDTO dto)
    {
        var name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("The name of the shelf is required.");
        }

#pragma warning disable CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons
#pragma warning disable CA1304 // Specify CultureInfo
#pragma warning disable CA1311 // Specify a culture or use an invariant version
        var isDuplicate = await context.Shelves
            .AnyAsync(x => x.OwnerId == shelf.OwnerId && x.Id != shelf.Id && x.Name.ToLower() == name.ToLower());
#pragma warning restore CA1311 // Specify a culture or use an invariant version
#pragma warning restore CA1304 // Specify CultureInfo
#pragma warning restore CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons

        if (isDuplicate)
        {
            throw new InvalidOperationException(StaticConstants.DuplicateExceptionKey);
        }

        shelf.Name = name;
        shelf.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
    }

    /// <summary>
    /// Lock the shelf until the end of the transaction, because several members can change its series at the same time.
    /// </summary>
    private static async Task<bool> LockShelfAsync(KapitelShelfDBContext context, Guid shelfId, Guid userId)
    {
        await context.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Shelves\" WHERE \"Id\" = {shelfId} FOR UPDATE");

        return await AccessibleShelvesQuery(context, userId).AnyAsync(x => x.Id == shelfId);
    }

    private async Task<List<ShelfDTO>> LoadShelfDtosAsync(IQueryable<ShelfModel> query)
    {
        var shelves = await query
            .AsNoTracking()

            .Include(x => x.Owner)
            .Include(x => x.Members)
                .ThenInclude(x => x.User)

            // only load the book that is shown as cover of each series
            .Include(x => x.Series)
                .ThenInclude(x => x.Series)
                    .ThenInclude(x => x.Books
                        .Where(b => b.Cover != null)
                        .OrderByDescending(b => b.SeriesNumber)
                        .Take(1))
                        .ThenInclude(x => x.Cover)
            .AsSplitQuery()

            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync();

        return shelves
            .Select(this.mapper.ShelfModelToShelfDto)
            .ToList();
    }
}
