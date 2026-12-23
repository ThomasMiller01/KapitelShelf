// <copyright file="AmazonScraper.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Watchlists;
using AmazonMetadataScraper = KapitelShelf.Api.Logic.MetadataScraper.AmazonScraper;

namespace KapitelShelf.Api.Logic.WatchlistScraper;

/// <summary>
/// Checks Amazon Kindle series for new volumes.
/// </summary>
/// <param name="mapper">The book metadata mapper.</param>
/// <param name="clients">The HTTP client factory.</param>
public partial class AmazonScraper(Mapper mapper, IHttpClientFactory clients) : IWatchlistScraper
{
    private DateTimeOffset nextRequest;

    /// <inheritdoc/>
    public string Provider => "Amazon";

    internal TimeSpan RequestSpacing { get; init; } = TimeSpan.FromMinutes(1);

    /// <inheritdoc/>
    public async Task<WatchlistScrapeResultDTO> Scrape(string source, string? seriesId, IEnumerable<string> knownBooks, CancellationToken token)
    {
        using var client = clients.CreateClient("Watchlist");
        AmazonMetadataScraper.SetHeaders(client);
        var seriesAsin = NormalizeAsin(seriesId);
        if (seriesAsin is null)
        {
            var asin = NormalizeAsin(source) ?? throw new InvalidDataException("Missing book ASIN.");
            var book = await this.ReadPage(client, asin, token);
            var card = book.DocumentNode.SelectSingleNode("//div[@id='cardContextDataContainer']");
            seriesAsin = NormalizeAsin(card?.GetAttributeValue("data-series-asin", string.Empty))
                ?? throw new InvalidDataException("Missing series ASIN.");
        }

        var listing = await this.ReadPage(client, $"{seriesAsin}?pageSize=50", token);
        var links = listing.DocumentNode.SelectNodes("//a[contains(concat(' ', normalize-space(@class), ' '), ' itemBookTitle ')]")
            ?? throw new InvalidDataException("Empty series listing.");

        var seen = knownBooks.Select(NormalizeAsin).ToHashSet();
        var volumes = new List<WatchlistResultModel>();
        WatchlistProviderIssueDTO? issue = null;
        foreach (var link in links)
        {
            var asin = NormalizeAsin(link.GetAttributeValue("href", string.Empty));
            if (asin is null)
            {
                issue = new(this.Provider, "failed", null);
                continue;
            }

            if (!seen.Add(asin))
            {
                continue;
            }

            string html;
            try
            {
                html = await this.Fetch(client, asin, token);
            }
            catch (WatchlistProviderDeferredException ex)
            {
                issue = new(this.Provider, "deferred", ex.RetryAt);
                break;
            }

            var details = AmazonMetadataScraper.ParseBookHtml(html);
            if (string.IsNullOrWhiteSpace(details.Title) || details.Volume is not > 0)
            {
                issue = new(this.Provider, "failed", null);
                continue;
            }

            var volume = mapper.MetadataDtoToWatchlistResultModel(details);
            volume.LocationType = LocationType.Kindle;
            volume.LocationUrl = asin;
            volumes.Add(volume);
        }

        return new(seriesAsin, volumes, issue);
    }

    private async Task<HtmlDocument> ReadPage(HttpClient client, string productPath, CancellationToken token)
    {
        var document = new HtmlDocument();
        document.LoadHtml(await this.Fetch(client, productPath, token));
        return document;
    }

    private async Task<string> Fetch(HttpClient client, string productPath, CancellationToken token)
    {
        // Quartz runs series sequentially, so the same spacing applies across series and runs.
        var delay = this.nextRequest - DateTimeOffset.UtcNow;
        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay, token);
        }

        this.nextRequest = DateTimeOffset.UtcNow.Add(this.RequestSpacing);
        using var response = await client.GetAsync(new Uri($"https://www.amazon.com/dp/{productPath}"), token);
        var retry = response.Headers.RetryAfter;
        if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable
            || (!response.IsSuccessStatusCode && retry is not null))
        {
            var until = retry?.Date ?? DateTimeOffset.UtcNow.Add(retry?.Delta ?? TimeSpan.FromHours(1));
            throw new WatchlistProviderDeferredException(until);
        }

        var html = await response.Content.ReadAsStringAsync(token);
        try
        {
            AmazonMetadataScraper.ThrowWhenBlocked(html);
        }
        catch (HttpRequestException ex) when (ex.Message == StaticConstants.MetadataScrapingBlockedKey)
        {
            throw new WatchlistProviderDeferredException(DateTimeOffset.UtcNow.AddHours(1));
        }

        response.EnsureSuccessStatusCode();
        return html;
    }

    private static string? NormalizeAsin(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var match = AsinRegex().Match(value.Trim());
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
    }

    [GeneratedRegex(@"(?:^|/dp/|/gp/product/)([A-Z0-9]{10})(?:$|[/#?])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AsinRegex();
}
