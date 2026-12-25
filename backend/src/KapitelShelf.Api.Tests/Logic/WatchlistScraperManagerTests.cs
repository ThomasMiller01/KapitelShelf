// <copyright file="WatchlistScraperManagerTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.Logic.WatchlistScraper;
using NSubstitute;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Tests provider selection for watchlist locations.
/// </summary>
[TestFixture]
public class WatchlistScraperManagerTests
{
    /// <summary>
    /// Kindle watchlists use the Amazon provider.
    /// </summary>
    [Test]
    public void GetScraper_UsesAmazonForKindle()
    {
        var manager = new WatchlistScraperManager(Testhelper.CreateMapper(), Substitute.For<IHttpClientFactory>());
        Assert.That(manager.GetScraper(LocationTypeDTO.Kindle).Provider, Is.EqualTo("Amazon"));
    }

    /// <summary>
    /// Unsupported watchlist locations have no provider.
    /// </summary>
    [Test]
    public void GetScraper_RejectsUnsupportedLocation()
    {
        var manager = new WatchlistScraperManager(Testhelper.CreateMapper(), Substitute.For<IHttpClientFactory>());
        Assert.Throws<ArgumentException>(() => manager.GetScraper((LocationTypeDTO)999));
    }
}
