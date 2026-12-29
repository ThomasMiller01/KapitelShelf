// <copyright file="WatchlistLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic.Exceptions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Watchlists;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="WatchlistLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="mapper">The mapper.</param>
/// <param name="seriesLogic">The series logic.</param>
/// <param name="booksLogic">The books logic.</param>
/// <param name="bookStorage">The book storage.</param>
/// <param name="metadataLogic">The metadata logic.</param>
/// <param name="scrapers">The watchlist scrapers.</param>
/// <param name="notifications">User notifications.</param>
/// <param name="logger">The logger.</param>
public class WatchlistLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    Mapper mapper,
    ISeriesLogic seriesLogic,
    IBooksLogic booksLogic,
    IBookStorage bookStorage,
    IMetadataLogic metadataLogic,
    IWatchlistScraperManager scrapers,
    INotificationsLogic notifications,
    ILogger<WatchlistLogic> logger) : IWatchlistLogic
{
    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly Mapper mapper = mapper;

    private readonly ISeriesLogic seriesLogic = seriesLogic;

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly IBookStorage bookStorage = bookStorage;

    private readonly IMetadataLogic metadataLogic = metadataLogic;

    /// <inheritdoc/>
    public List<WatchlistProviderIssueDTO> ProviderIssues { get; } = [];

    /// <inheritdoc/>
    public async Task<List<WatchlistDTO>> GetWatchlistAsync(Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var watchlists = await context.Watchlist
            .AsNoTracking()
            .Include(x => x.Series)
            .Where(x => x.UserId == userId)

            // 1. Order first all series with watchlist items
            .OrderByDescending(sw =>
                context.WatchlistResults
                    .Any(r => r.SeriesId == sw.SeriesId))

            // 2. Order by the watchlist item release date
            .ThenBy(sw =>
                context.WatchlistResults
                    .Where(r => r.SeriesId == sw.SeriesId)
                    .Min(r => (DateTime?)(object?)r.ReleaseDate))

            // 3. Then by the latest book in the series release date (but sort by earliest book)
            .ThenBy(sw =>
                sw.Series.Books
                    .Max(b => (DateTime?)(object?)b.ReleaseDate))

            .Select(sw => new
            {
                Watchlist = sw,
                Items = context.WatchlistResults
                    .Where(r => r.SeriesId == sw.SeriesId)
                    .OrderBy(r => (DateTime?)(object?)r.ReleaseDate)
                    .ThenBy(r => r.Volume)
                    .ToList(),
            })
            .ToListAsync();

        return watchlists.Select(x =>
        {
            var dto = this.mapper.WatchlistModelToSeriesWatchlistDto(x.Watchlist);
            dto.Items = x.Items.Select(this.mapper.WatchlistResultModelToBookDto).ToList();
            return dto;
        }).ToList();
    }

    /// <inheritdoc/>
    public async Task<bool> IsOnWatchlist(Guid seriesId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Watchlist
            .AnyAsync(x => x.SeriesId == seriesId && x.UserId == userId);
    }

    /// <inheritdoc/>
    public async Task<WatchlistDTO?> AddToWatchlist(Guid seriesId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var series = await this.seriesLogic.GetSeriesByIdAsync(seriesId);
        if (series is null)
        {
            return null;
        }

        if (series.LastVolume?.Location?.Type is not null && !StaticConstants.LocationsSupportSeriesWatchlist.Contains(series.LastVolume.Location.Type))
        {
            throw new ArgumentException($"Location '{series.LastVolume.Location.Type}' does not support watchlists.");
        }

        var existingWatchlist = await context.Watchlist
            .Where(x => x.SeriesId == seriesId && x.UserId == userId)
            .AnyAsync();

        if (existingWatchlist)
        {
            throw new ArgumentException($"Series '{series.Name}' is already on the watchlist.");
        }

        var watchlistModel = new WatchlistModel
        {
            Id = Guid.NewGuid(),
            SeriesId = series.Id,
            UserId = userId,
        };

        await context.Watchlist.AddAsync(watchlistModel);
        await context.SaveChangesAsync();

        // set the series for mapping
        watchlistModel.Series = this.mapper.SeriesDtoToSeriesModel(series);

        return this.mapper.WatchlistModelToSeriesWatchlistDto(watchlistModel);
    }

    /// <inheritdoc/>
    public async Task<WatchlistDTO?> RemoveFromWatchlist(Guid seriesId, Guid userId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        await using var transaction = await context.Database.BeginTransactionAsync();
        var seriesWatchlistModel = await context.Watchlist
            .Include(x => x.Series)
            .FirstOrDefaultAsync(x => x.SeriesId == seriesId && x.UserId == userId);

        if (seriesWatchlistModel is null)
        {
            return null;
        }

        context.Watchlist.Remove(seriesWatchlistModel);
        await context.SaveChangesAsync();

        // delete the series watchlist results, if no other users is watching this series
        var stillWatched = await context.Watchlist.AnyAsync(x => x.SeriesId == seriesId);
        if (!stillWatched)
        {
            await context.WatchlistResults
                .Where(r => r.SeriesId == seriesId)
                .ExecuteDeleteAsync();
        }

        await transaction.CommitAsync();
        return this.mapper.WatchlistModelToSeriesWatchlistDto(seriesWatchlistModel);
    }

    /// <inheritdoc/>
    public async Task<WatchlistProviderIssueDTO?> UpdateWatchlist(
        Guid seriesId, IReadOnlyList<WatchlistProviderIssueDTO> issues, Action<int> reportProgress, CancellationToken token)
    {
        await using var db = await this.dbContextFactory.CreateDbContextAsync(token);
        var series = await db.Series.AsNoTracking()
            .Include(x => x.Books).ThenInclude(x => x.Location)
            .SingleOrDefaultAsync(x => x.Id == seriesId, token);
        var location = series?.Books.OrderByDescending(b => b.SeriesNumber).FirstOrDefault()?.Location;
        if (series is null || string.IsNullOrWhiteSpace(location?.Url))
        {
            return new("Watchlist", "failed", null, "The series or its latest book URL is missing.");
        }

        var scraper = scrapers.GetScraper(this.mapper.LocationTypeToLocationTypeDto(location.Type));
        if (issues.Any(issue => issue.Provider == scraper.Provider))
        {
            return null;
        }

        var watchers = await db.Watchlist.Where(w => w.SeriesId == seriesId).ToListAsync(token);
        if (watchers.Count == 0)
        {
            return null;
        }

        var seriesKey = watchers.FirstOrDefault(w => w.ProviderSeriesId != null)?.ProviderSeriesId;
        var known = series.Books.Where(b => b.Location?.Type == location.Type)
            .Select(b => b.Location!.Url).OfType<string>().ToList();
        var results = await db.WatchlistResults
            .Where(r => r.SeriesId == seriesId && r.LocationType == location.Type)
            .Select(r => new { r.LocationUrl, r.ReleaseDate, r.DetailsCheckedAt })
            .ToListAsync(token);

        var now = DateTimeOffset.UtcNow;
        foreach (var cached in results)
        {
            // Provider release dates are stored as text. Unknown dates still get weekly checks.
            var released = DateTime.TryParse(cached.ReleaseDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && date.Date <= now.UtcDateTime.Date;
            if (released || cached.DetailsCheckedAt > now.AddDays(-7))
            {
                known.Add(cached.LocationUrl);
            }
        }

        WatchlistScrapeResultDTO result;
        try
        {
            result = await scraper.Scrape(location.Url, seriesKey, known, series.Books.Max(b => b.SeriesNumber), reportProgress, token);
        }
        catch (WatchlistProviderDeferredException ex)
        {
            return new(scraper.Provider, "deferred", ex.RetryAt);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogError(ex, "{Provider} failed for series {SeriesId}", scraper.Provider, seriesId);
            result = new(seriesKey, [], WatchlistProviderIssueDTO.Failed(scraper.Provider, ex));
        }

        foreach (var watcher in watchers)
        {
            watcher.ProviderSeriesId = result.ProviderSeriesId ?? seriesKey;

            // Rotate failed checks behind other due series. Deferred checks can resume after Retry-After.
            if (result.Issue?.RetryAt is null)
            {
                watcher.LastChecked = DateTime.UtcNow;
            }
        }

        var added = await SaveVolumes(db, series, result.Volumes, token);
        foreach (var volume in added)
        {
            foreach (var watcher in watchers)
            {
                _ = notifications.AddNotification(
                    "WatchlistNewVolumeFound",
                    titleArgs: [series.Name],
                    messageArgs: [volume.Volume ?? 0, volume.Title],
                    type: NotificationTypeDto.Info,
                    severity: NotificationSeverityDto.Medium,
                    source: "Watchlist",
                    userId: watcher.UserId);
            }
        }

        return result.Issue;
    }

    /// <inheritdoc/>
    public async Task<(BookDTO? Book, bool AlreadyExisted)> AddResultToLibrary(Guid resultId, Guid? userId = null)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var result = await context.WatchlistResults
            .Include(x => x.Series)
            .FirstOrDefaultAsync(x => x.Id == resultId);

        if (result is null)
        {
            return (null, false);
        }

        // add result to library
        var createBookDto = this.mapper.WatchlistResultModelToCreateBookDto(result);
        BookDTO? bookDto;
        var alreadyExisted = false;
        try
        {
            bookDto = await this.booksLogic.CreateBookAsync(createBookDto, userId: userId);
        }
        catch (DuplicateBookException ex)
        {
            if (userId is null || ex.Match is null)
            {
                throw new ArgumentException($"Already exists: \"{result.Title}\"", ex);
            }

            await this.booksLogic.AddToLibraryAsync(ex.Match.Id, userId.Value);
            bookDto = ex.Match;
            alreadyExisted = true;
        }

        if (bookDto is null)
        {
            return (null, false);
        }

        // upload cover, but don't change an existing book
        if (!alreadyExisted && result.CoverUrl is not null)
        {
            var (coverBytes, _) = await this.metadataLogic.ProxyCover(result.CoverUrl);
            var coverFile = coverBytes.ToFile("cover.png");

            var cover = await this.bookStorage.Save(bookDto.Id, coverFile);

            bookDto.Cover = cover;
            await this.booksLogic.UpdateBookAsync(bookDto.Id, bookDto);
        }

        // remove result from watchlist results
        context.WatchlistResults.Remove(result);
        await context.SaveChangesAsync();

        return (bookDto, alreadyExisted);
    }

    private static async Task<List<WatchlistResultModel>> SaveVolumes(
        KapitelShelfDBContext db, SeriesModel series, IReadOnlyList<WatchlistResultModel> volumes, CancellationToken token)
    {
        var existing = await db.WatchlistResults.Where(x => x.SeriesId == series.Id).ToListAsync(token);
        var added = new List<WatchlistResultModel>();
        var lastVolume = series.Books.Max(x => x.SeriesNumber);
        foreach (var volume in volumes)
        {
            if (volume.Volume is null || volume.Volume <= lastVolume
                || string.IsNullOrWhiteSpace(volume.Title)
                || series.Books.Any(book => book.Title == volume.Title
                    || (book.Location?.Type == volume.LocationType && book.Location.Url == volume.LocationUrl)))
            {
                continue;
            }

            volume.SeriesId = series.Id;
            volume.DetailsCheckedAt = DateTimeOffset.UtcNow;
            var current = existing.FirstOrDefault(x => x.LocationType == volume.LocationType && x.LocationUrl == volume.LocationUrl)
                ?? existing.FirstOrDefault(x => x.Volume == volume.Volume);
            if (current is null)
            {
                volume.Id = Guid.NewGuid();
                existing.Add(volume);
                added.Add(volume);
                db.WatchlistResults.Add(volume);
            }
            else
            {
                Merge(current, volume);
            }
        }

        await db.SaveChangesAsync(token);
        return added;
    }

    private static void Merge(WatchlistResultModel current, WatchlistResultModel incoming)
    {
        current.Title = incoming.Title;
        current.Description = NonBlank(incoming.Description, current.Description);
        current.ReleaseDate = NonBlank(incoming.ReleaseDate, current.ReleaseDate);
        current.CoverUrl = NonBlank(incoming.CoverUrl, current.CoverUrl);
        current.Pages = incoming.Pages is > 0 ? incoming.Pages : current.Pages;
        current.Authors = MergeValues(current.Authors, incoming.Authors);
        current.Categories = MergeValues(current.Categories, incoming.Categories);
        current.Tags = MergeValues(current.Tags, incoming.Tags);

        // Freshness applies to the identifier whose details were checked.
        if (current.LocationType == incoming.LocationType && current.LocationUrl == incoming.LocationUrl)
        {
            current.DetailsCheckedAt = incoming.DetailsCheckedAt;
        }
    }

    private static string? NonBlank(string? value, string? fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value;

    private static List<string> MergeValues(List<string> current, List<string> incoming) =>
        current.Union(incoming.Where(x => !string.IsNullOrWhiteSpace(x)), StringComparer.OrdinalIgnoreCase).ToList();
}
