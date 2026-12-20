// <copyright file="WatchlistScraperManager.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;
using KapitelShelf.Api.Logic.WatchlistScraper;
using KapitelShelf.Api.Mappings;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Resolves the scraper for a watched series' location type.
/// </summary>
/// <param name="mapper">The book metadata mapper.</param>
/// <param name="clients">The HTTP client factory.</param>
public class WatchlistScraperManager(Mapper mapper, IHttpClientFactory clients) : IWatchlistScraperManager
{
    private readonly AmazonScraper amazon = new(mapper, clients);

    /// <inheritdoc/>
    public IWatchlistScraper GetScraper(LocationTypeDTO locationType) => locationType switch
    {
        LocationTypeDTO.Kindle => this.amazon,
        _ => throw new ArgumentException("Unsupported watchlist location type.", nameof(locationType)),
    };
}
