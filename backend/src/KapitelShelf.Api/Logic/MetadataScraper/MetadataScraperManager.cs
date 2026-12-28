// <copyright file="MetadataScraperManager.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Runtime.CompilerServices;
using FuzzySharp;
using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.MetadataScraper;

[assembly: InternalsVisibleTo("KapitelShelf.Api.Tests")]

namespace KapitelShelf.Api.Logic.MetadataScraper;

/// <summary>
/// Book metadata scraper factory.
/// </summary>
public class MetadataScraperManager : IMetadataScraperManager
{
    private readonly Dictionary<MetadataSources, Type> metadataScraper;

    private readonly IDynamicSettingsManager settingsManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="MetadataScraperManager"/> class.
    /// </summary>
    /// <param name="settingsManager">The dynamic settings manager.</param>
    public MetadataScraperManager(IDynamicSettingsManager settingsManager)
        : this(
            new Dictionary<MetadataSources, Type>
            {
                { MetadataSources.OpenLibrary, typeof(OpenLibraryScraper) },
                { MetadataSources.Amazon, typeof(AmazonScraper) },
                { MetadataSources.GoogleBooks, typeof(GoogleScraper) },
            },
            settingsManager)
    {
    }

    // Needed for unit tests
    internal MetadataScraperManager(Dictionary<MetadataSources, Type> metadataScraper, IDynamicSettingsManager settingsManager)
    {
        this.metadataScraper = metadataScraper;
        this.settingsManager = settingsManager;
    }

    /// <inheritdoc/>
    public async Task<List<MetadataDTO>> Scrape(MetadataSources source, string title)
    {
        // get new parser foreach file
        var scraper = this.GetNewScraper(source);

        var metadata = await scraper.Scrape(title);

        // extend metadata results with scores for later sorting
        foreach (var item in metadata)
        {
            item.TitleMatchScore = Fuzz.Ratio(item.Title, title);
            item.CompletenessScore = GetCompletenessScore(item);
        }

        return metadata;
    }

    /// <inheritdoc/>
    public async Task<List<MetadataSources>> GetAvailableSourcesAsync()
    {
        var sources = new List<MetadataSources>();

        foreach (var source in this.metadataScraper.Keys.Order())
        {
            if (await this.GetNewScraper(source).IsConfigured())
            {
                sources.Add(source);
            }
        }

        return sources;
    }

    /// <inheritdoc/>
    public IMetadataScraper GetNewScraper(MetadataSources source)
    {
        // get scraper for this source
        var scraperType = this.metadataScraper
            .FirstOrDefault(x => x.Key == source).Value
            ?? throw new ArgumentException("Unsupported metadata source", source.ToString());

        // create new scraper foreach request
        object[] arguments = scraperType == typeof(GoogleScraper) ? [this.settingsManager] : [];
        var scraper = Activator.CreateInstance(scraperType, arguments) as IMetadataScraper ?? throw new ArgumentException("Scraper must be set");
        return scraper;
    }

    /// <summary>
    /// Compute the completeness score of the metadata.
    /// </summary>
    /// <param name="metadata">The metadata.</param>
    /// <returns>The completeness score.</returns>
    internal static int GetCompletenessScore(MetadataDTO metadata)
    {
        int score = 0;

        if (!string.IsNullOrWhiteSpace(metadata.Title))
        {
            score++;
        }

        if (metadata.Authors != null && metadata.Authors.Count > 0)
        {
            score++;
        }

        if (!string.IsNullOrWhiteSpace(metadata.ReleaseDate))
        {
            score++;
        }

        if (!string.IsNullOrWhiteSpace(metadata.Description))
        {
            score++;
        }

        if (!string.IsNullOrWhiteSpace(metadata.Series))
        {
            score++;
        }

        if (metadata.Volume.HasValue)
        {
            score++;
        }

        if (metadata.Pages.HasValue)
        {
            score++;
        }

        if (!string.IsNullOrWhiteSpace(metadata.CoverUrl))
        {
            score++;
        }

        if (metadata.Categories != null && metadata.Categories.Count > 0)
        {
            score++;
        }

        if (metadata.Tags != null && metadata.Tags.Count > 0)
        {
            score++;
        }

        return score;
    }
}
