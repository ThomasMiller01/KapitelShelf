// <copyright file="LibraryContextExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.CloudStorage;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Extensions;

/// <summary>
/// Extension methods to change the libraries of profiles.
/// </summary>
public static class LibraryContextExtensions
{
    /// <summary>
    /// Adds a series to the library of a profile.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="userId">The profile id.</param>
    /// <returns>False if the series or the profile was not found, otherwise true.</returns>
    public static async Task<bool> AddSeriesToLibraryAsync(this KapitelShelfDBContext context, Guid seriesId, Guid userId)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (await context.LibrarySeries.AnyAsync(x => x.SeriesId == seriesId && x.UserId == userId))
        {
            return true;
        }

        if (!await context.Series.AnyAsync(x => x.Id == seriesId) || !await context.Profiles.AnyAsync(x => x.Id == userId))
        {
            return false;
        }

        context.LibrarySeries.Add(new LibrarySeriesModel { SeriesId = seriesId, UserId = userId });
        await context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Adds a series to all libraries that contain one of the source series, so that books moved to it don't disappear from them.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="sourceSeriesIds">The ids of the series the books came from.</param>
    /// <param name="targetSeriesId">The id of the series the books were moved to.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static async Task InheritLibrariesAsync(this KapitelShelfDBContext context, List<Guid> sourceSeriesIds, Guid targetSeriesId)
    {
        ArgumentNullException.ThrowIfNull(context);

        var userIds = await context.LibrarySeries
            .Where(x => sourceSeriesIds.Contains(x.SeriesId)
                && !context.LibrarySeries.Any(l => l.SeriesId == targetSeriesId && l.UserId == x.UserId))
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync();
        context.LibrarySeries.AddRange(userIds.Select(x => new LibrarySeriesModel { SeriesId = targetSeriesId, UserId = x }));

        // the storages already added these books, so the next scan must not add them again
        var storageIds = await context.CloudStorageSeries
            .Where(x => sourceSeriesIds.Contains(x.SeriesId)
                && !context.CloudStorageSeries.Any(s => s.SeriesId == targetSeriesId && s.StorageId == x.StorageId))
            .Select(x => x.StorageId)
            .Distinct()
            .ToListAsync();
        context.CloudStorageSeries.AddRange(storageIds.Select(x => new CloudStorageSeriesModel { SeriesId = targetSeriesId, StorageId = x }));

        await context.SaveChangesAsync();
    }
}
