// <copyright file="IWatchlistScraperManager.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// Interface for a watchlist scraper factory.
/// </summary>
public interface IWatchlistScraperManager
{
    /// <summary>
    /// Gets the scraper for the given location type.
    /// </summary>
    /// <param name="locationType">The location type.</param>
    /// <returns>The watchlist scraper.</returns>
    IWatchlistScraper GetScraper(LocationTypeDTO locationType);
}
