// <copyright file="MetadataScraperManagerTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.DTOs.Settings;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.MetadataScraper;
using KapitelShelf.Api.Logic.MetadataScraper;
using KapitelShelf.Api.Resources;
using NSubstitute;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Unit tests for the MetadataScraperManager class.
/// </summary>
public class MetadataScraperManagerTests
{
    private MetadataScraperManager testee;
    private IDynamicSettingsManager settingsManager;
    private static List<MetadataDTO> scraperReturnList;

    /// <summary>
    /// Setup: Use a dictionary that points to our fake/mock scraper type.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        scraperReturnList = null!;
        var scraperDict = new Dictionary<MetadataSources, Type>
        {
            { MetadataSources.OpenLibrary, typeof(FakeScraper) },
        };
        this.settingsManager = Substitute.For<IDynamicSettingsManager>();
        this.testee = new MetadataScraperManager(scraperDict, this.settingsManager);
    }

    /// <summary>
    /// Tests Scrape returns and scores data from the scraper.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Scrape_ReturnsScoredData()
    {
        // Setup
        scraperReturnList =
        [
            new MetadataDTO
            {
                Title = "Match",
                Authors = ["A"],
                ReleaseDate = "2023",
                Description = "Description",
                Series = "S",
                Volume = 1,
                Pages = 100,
                CoverUrl = "url",
                Categories = ["category"],
                Tags = ["tag"],
            },
            new MetadataDTO
            {
                Title = "Other",
                Authors = [],
                ReleaseDate = null,
                Description = null,
            },
        ];

        // Execute
        var result = await this.testee.Scrape(MetadataSources.OpenLibrary, "Match");

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Title, Is.EqualTo("Match"));
            Assert.That(result[0].TitleMatchScore, Is.GreaterThan(0));
            Assert.That(result[0].CompletenessScore, Is.GreaterThan(result[1].CompletenessScore));
        });
    }

    /// <summary>
    /// Tests Scrape throws if scraper type is missing.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scrape_ThrowsIfScraperMissing()
    {
        // Setup
        var manager = new MetadataScraperManager([], this.settingsManager);

        // Execute and Assert
        var ex = await Assert.ThrowsAsync<ArgumentException>(async () => await manager.Scrape(MetadataSources.OpenLibrary, "title"));
        Assert.That(ex!.Message, Does.Contain("Unsupported metadata source"));
    }

    /// <summary>
    /// Tests Scrape throws if scraper type does not implement IMetadataScraper.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scrape_ThrowsIfScraperInvalid()
    {
        var scraperDict = new Dictionary<MetadataSources, Type>
        {
            { MetadataSources.OpenLibrary, typeof(object) },
        };
        var manager = new MetadataScraperManager(scraperDict, this.settingsManager);

        var ex = await Assert.ThrowsAsync<ArgumentException>(async () => await manager.Scrape(MetadataSources.OpenLibrary, "title"));
        Assert.That(ex!.Message, Does.Contain("Scraper must be set"));
    }

    /// <summary>
    /// Tests that Scrape returns an empty list if scraper returns empty.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Scrape_ReturnsEmptyList_IfScraperReturnsNone()
    {
        scraperReturnList = [];

        var result = await this.testee.Scrape(MetadataSources.OpenLibrary, "title");
        Assert.That(result, Is.Empty);
    }

    /// <summary>
    /// Tests that GoogleBooks is only available if an api key is configured.
    /// </summary>
    /// <param name="apiKey">The configured api key.</param>
    /// <param name="expected">Whether GoogleBooks should be available.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [TestCase("", false)]
    [TestCase("  ", false)]
    [TestCase("api-key", true)]
    public async Task GetAvailableSourcesAsync_ContainsGoogleBooks_OnlyWithApiKey(string apiKey, bool expected)
    {
        // Setup
        this.settingsManager.GetAsync<string>(StaticConstants.DynamicSettingMetadataGoogleBooksApiKey)
            .Returns(new SettingsDTO<string> { Value = apiKey });
        var manager = new MetadataScraperManager(this.settingsManager);

        // Execute
        var result = await manager.GetAvailableSourcesAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Contains(MetadataSources.GoogleBooks), Is.EqualTo(expected));
            Assert.That(result, Does.Contain(MetadataSources.OpenLibrary));
            Assert.That(result, Does.Contain(MetadataSources.Amazon));
        });
    }

    /// <summary>
    /// Tests that every metadata source has a scraper that can be created.
    /// </summary>
    /// <param name="source">The metadata source.</param>
    [Test]
    public void GetNewScraper_CreatesScraper_ForEverySource([Values] MetadataSources source)
    {
        var manager = new MetadataScraperManager(this.settingsManager);

        Assert.That(manager.GetNewScraper(source), Is.Not.Null);
    }

    /// <summary>
    /// A fake metadata scraper for testing.
    /// </summary>
    private sealed class FakeScraper : IMetadataScraper
    {
        public Task<bool> IsConfigured() => Task.FromResult(true);

        public Task<List<MetadataDTO>> Scrape(string title) => Task.FromResult(scraperReturnList ?? []);
    }
}
