// <copyright file="AmazonScraper.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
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
    public async Task<WatchlistScrapeResultDTO> Scrape(string source, string? seriesId, IEnumerable<string> knownBooks, int lastVolume, Action<int> reportProgress, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(reportProgress);

        Action<double> Stage(int start, int end)
        {
            return fraction => reportProgress(start + (int)((end - start) * fraction));
        }

        using var client = clients.CreateClient("Watchlist");
        AmazonMetadataScraper.SetHeaders(client);
        var seriesAsin = NormalizeAsin(seriesId);
        if (seriesAsin is null)
        {
            var asin = NormalizeAsin(source) ?? throw new InvalidDataException("Missing book ASIN.");
            var book = await this.ReadPage(client, asin, Stage(0, 10), token);
            var card = book.DocumentNode.SelectSingleNode("//div[@id='cardContextDataContainer']");
            seriesAsin = NormalizeAsin(card?.GetAttributeValue("data-series-asin", string.Empty))
                ?? throw new InvalidDataException("Missing series ASIN.");
        }

        // Reserve 20% for discovery and listing, and leave completion to the task after saving.
        reportProgress(10);
        var listing = await this.ReadPage(client, $"{seriesAsin}?pageSize=50", Stage(10, 20), token);
        reportProgress(20);
        var links = listing.DocumentNode.SelectNodes("//a[contains(concat(' ', normalize-space(@class), ' '), ' itemBookTitle ')]")
            ?? throw new InvalidDataException("Empty series listing.");

        var seen = knownBooks.Select(NormalizeAsin).ToHashSet();
        var volumes = new List<WatchlistResultModel>();
        WatchlistProviderIssueDTO? issue = null;
        var pending = new List<string>();
        foreach (var link in links)
        {
            // Entries without a readable number are still fetched, since the book page may provide it.
            if (ParseListedVolume(link) <= lastVolume)
            {
                continue;
            }

            var asin = NormalizeAsin(link.GetAttributeValue("href", string.Empty));
            if (asin is null)
            {
                issue = new(this.Provider, "failed", null, "A volume link is missing its Amazon ASIN.");
                continue;
            }

            if (seen.Add(asin))
            {
                pending.Add(asin);
            }
        }

        for (var index = 0; index < pending.Count; index++)
        {
            var asin = pending[index];
            var start = 20 + (79 * index / pending.Count);
            var end = 20 + (79 * (index + 1) / pending.Count);

            string html;
            try
            {
                html = await this.Fetch(client, asin, Stage(start, end), token);
                reportProgress(end);
            }
            catch (WatchlistProviderDeferredException ex)
            {
                issue = new(this.Provider, "deferred", ex.RetryAt);
                break;
            }

            var details = AmazonMetadataScraper.ParseBookHtml(html);
            if (string.IsNullOrWhiteSpace(details.Title) || details.Volume is not > 0)
            {
                issue = new(this.Provider, "failed", null, "A book is missing its title or volume number.");
                continue;
            }

            var volume = mapper.MetadataDtoToWatchlistResultModel(details);
            volume.LocationType = LocationType.Kindle;
            volume.LocationUrl = asin;
            volumes.Add(volume);
        }

        return new(seriesAsin, volumes, issue);
    }

    private async Task<HtmlDocument> ReadPage(HttpClient client, string productPath, Action<double> reportWait, CancellationToken token)
    {
        var document = new HtmlDocument();
        document.LoadHtml(await this.Fetch(client, productPath, reportWait, token));
        return document;
    }

    private async Task<string> Fetch(HttpClient client, string productPath, Action<double> reportWait, CancellationToken token)
    {
        // Quartz runs series sequentially, so the same spacing applies across series and runs.
        var delay = this.nextRequest - DateTimeOffset.UtcNow;
        var initialDelay = delay;
        while (delay > TimeSpan.Zero)
        {
            reportWait(1 - (delay / initialDelay));
            await Task.Delay(delay > TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : delay, token);
            delay = this.nextRequest - DateTimeOffset.UtcNow;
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

    private static int? ParseListedVolume(HtmlNode link)
    {
        var label = link
            .SelectSingleNode("ancestor::div[contains(concat(' ', normalize-space(@class), ' '), ' series-childAsin-item ')][1]")?
            .SelectSingleNode(".//span[contains(concat(' ', normalize-space(@class), ' '), ' itemPositionLabel ')]");
        return int.TryParse(label?.InnerText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var volume) ? volume : null;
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
