// <copyright file="GoogleScraper.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json;
using KapitelShelf.Api.DTOs.MetadataScraper;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;

namespace KapitelShelf.Api.Logic.MetadataScraper;

/// <summary>
/// The Google metadata scraper.
/// </summary>
/// <param name="settingsManager">The dynamic settings manager.</param>
/// <param name="httpClient">The http client.</param>
public class GoogleScraper(IDynamicSettingsManager settingsManager, HttpClient httpClient) : MetadataScraperBase
{
    private readonly IDynamicSettingsManager settingsManager = settingsManager;

    private readonly HttpClient httpClient = httpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="GoogleScraper"/> class.
    /// </summary>
    /// <param name="settingsManager">The dynamic settings manager.</param>
    public GoogleScraper(IDynamicSettingsManager settingsManager)
        : this(settingsManager, CreateHttpClient())
    {
    }

    /// <inheritdoc />
    public override async Task<bool> IsConfigured() => await this.GetApiKeyAsync() is not null;

    /// <inheritdoc />
    public override async Task<List<MetadataDTO>> Scrape(string title)
    {
        // google rejects requests without an api key
        var apiKey = await this.GetApiKeyAsync()
            ?? throw new InvalidOperationException(StaticConstants.MetadataSourceNotConfiguredKey);

        var results = new List<MetadataDTO>();

        var url = $"https://www.googleapis.com/books/v1/volumes?q={Uri.EscapeDataString(title)}&maxResults={Limit}";
        using var response = await ScrapeRetryPolicy.ExecuteAsync(async () =>
        {
            // sent as header, to keep the api key out of the url
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-Goog-Api-Key", apiKey);
            return await this.httpClient.SendAsync(request);
        });
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);

        if (!document.RootElement.TryGetProperty("items", out var items))
        {
            return results;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("volumeInfo", out var info))
            {
                continue;
            }

            string? coverUrl = null;
            if (info.TryGetProperty("imageLinks", out var imgLinks) && imgLinks.TryGetProperty("thumbnail", out var thumbnail))
            {
                var httpCoverUrl = thumbnail.GetString();
                var httpsCoverUrl = httpCoverUrl?.Replace("http://", "https://", StringComparison.OrdinalIgnoreCase);

                coverUrl = httpCoverUrl;
            }

            var metadata = new MetadataDTO
            {
                Title = info.GetPropertyOrDefault("title") ?? title,
                Authors = info.GetArrayOrDefault("authors"),
                Description = info.GetPropertyOrDefault("description"),
                Series = null, // Google Books API doesn't directly expose series
                Volume = null,
                ReleaseDate = info.GetPropertyOrDefault("publishedDate"),
                Pages = info.GetIntOrNull("pageCount"),
                CoverUrl = coverUrl,
                Categories = info.GetArrayOrDefault("categories"),
                Tags = [],
            };

            results.Add(metadata);
        }

        return results;
    }

    /// <summary>
    /// Get the configured Google Books API key.
    /// </summary>
    /// <returns>The api key, or null if it is not configured.</returns>
    private async Task<string?> GetApiKeyAsync()
    {
        var setting = await this.settingsManager.GetAsync<string>(StaticConstants.DynamicSettingMetadataGoogleBooksApiKey);
        return string.IsNullOrWhiteSpace(setting.Value) ? null : setting.Value.Trim();
    }
}
