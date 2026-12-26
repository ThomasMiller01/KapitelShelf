// <copyright file="IWatchlistScraper.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Watchlist;

namespace KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;

/// <summary>
/// A provider that can check a watched series.
/// </summary>
public interface IWatchlistScraper
{
    /// <summary>
    /// Gets the display name and rate-limit key for the provider.
    /// </summary>
    string Provider { get; }

    /// <summary>Check the listing and fetch details only for unknown books after the latest owned volume.</summary>
    /// <param name="source">A book in the series.</param>
    /// <param name="seriesId">Cached provider series identifier.</param>
    /// <param name="knownBooks">Owned or recently checked books.</param>
    /// <param name="lastVolume">Latest owned volume; listed volumes up to this number are skipped.</param>
    /// <param name="reportProgress">Report the current series percentage.</param>
    /// <param name="token">Task cancellation.</param>
    /// <returns>Discovered books and any provider issue.</returns>
    Task<WatchlistScrapeResultDTO> Scrape(string source, string? seriesId, IEnumerable<string> knownBooks, int lastVolume, Action<int> reportProgress, CancellationToken token);
}
