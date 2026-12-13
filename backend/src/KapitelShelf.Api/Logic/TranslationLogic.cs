// <copyright file="TranslationLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Text.Json;
using KapitelShelf.Api.DTOs.Translation;
using KapitelShelf.Api.Settings;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Looks up translations and definitions with the configured providers.
/// </summary>
/// <param name="settings">The KapitelShelf settings.</param>
/// <param name="httpClientFactory">The HTTP client factory.</param>
public class TranslationLogic(KapitelShelfSettings settings, IHttpClientFactory httpClientFactory)
{
    /// <summary>
    /// Gets the languages supported by the configured provider.
    /// </summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The supported languages, or an empty list when translation is disabled.</returns>
    public async Task<(HttpStatusCode Status, TranslationLanguage[]? Languages)> GetLanguagesAsync(CancellationToken cancellationToken)
    {
        if (GetEndpoint(settings.Translation.BaseUrl, "languages") is not { } endpoint)
        {
            return (HttpStatusCode.OK, []);
        }

        try
        {
            using var client = this.CreateClient();
            var languages = await client.GetFromJsonAsync<TranslationLanguage[]>(endpoint, cancellationToken);
            return languages is null ? (HttpStatusCode.BadGateway, null) : (HttpStatusCode.OK, languages);
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }
    }

    /// <summary>
    /// Translates text using the configured provider.
    /// </summary>
    /// <param name="request">The text and language pair.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The translated text.</returns>
    public async Task<(HttpStatusCode Status, TranslationResult? Translation)> TranslateAsync(TranslationRequest? request, CancellationToken cancellationToken)
    {
        if (GetEndpoint(settings.Translation.BaseUrl, "translate") is not { } endpoint)
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Text) || request.Source == request.Target || request.Target == "auto")
        {
            return (HttpStatusCode.BadRequest, null);
        }

        try
        {
            using var client = this.CreateClient();
            var payload = new
            {
                q = request.Text.Trim(),
                source = request.Source,
                target = request.Target,
                format = "text",
                api_key = settings.Translation.ApiKey ?? string.Empty,
            };
            using var response = await client.PostAsJsonAsync(endpoint, payload, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return (int)response.StatusCode switch
                {
                    400 => (HttpStatusCode.BadRequest, null),
                    429 => (HttpStatusCode.TooManyRequests, null),
                    _ => (HttpStatusCode.BadGateway, null),
                };
            }

            var result = await response.Content.ReadFromJsonAsync<TranslationResult>(cancellationToken);
            return string.IsNullOrWhiteSpace(result?.TranslatedText) ? (HttpStatusCode.BadGateway, null) : (HttpStatusCode.OK, result);
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }
    }

    /// <summary>
    /// Gets the editions installed on the self-hosted dictionary service.
    /// </summary>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The installed editions and lookup status.</returns>
    public async Task<(HttpStatusCode Status, string[]? Languages)> GetMeaningLanguagesAsync(CancellationToken cancellationToken)
    {
        if (GetEndpoint(settings.Translation.DictionaryBaseUrl, "v1/editions") is not { } endpoint)
        {
            return (HttpStatusCode.OK, []);
        }

        try
        {
            using var client = httpClientFactory.CreateClient("Dictionary");
            var result = await client.GetFromJsonAsync<DictionaryEditions>(endpoint, cancellationToken);
            return result?.Editions is { } editions ? (HttpStatusCode.OK, editions) : (HttpStatusCode.BadGateway, null);
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }
    }

    /// <summary>
    /// Gets definitions for a selected word.
    /// </summary>
    /// <param name="request">The selected word and dictionary edition.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The matching definitions and lookup status.</returns>
    public async Task<(HttpStatusCode Status, WordMeaning[]? Meanings)> GetMeaningAsync(MeaningRequest? request, CancellationToken cancellationToken)
    {
        var word = request?.Word?.Trim();
        if (string.IsNullOrWhiteSpace(word) || word.Length > 100 || word.Any(char.IsWhiteSpace) ||
            !word.Any(char.IsLetter) || string.IsNullOrWhiteSpace(request?.Language))
        {
            return (HttpStatusCode.BadRequest, null);
        }

        if (GetEndpoint(settings.Translation.DictionaryBaseUrl, "v1/editions") is null)
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }

        try
        {
            var editionCode = request.Language;
            if (editionCode == "auto")
            {
                var (status, editions) = await this.GetMeaningLanguagesAsync(cancellationToken);
                if (editions is null)
                {
                    return (status, null);
                }

                if (editions.Length == 0)
                {
                    return (HttpStatusCode.OK, []);
                }

                if (GetEndpoint(settings.Translation.BaseUrl, "detect") is { } detectEndpoint)
                {
                    var detected = await this.DetectLanguageAsync(detectEndpoint, word, cancellationToken);
                    editionCode = editions.FirstOrDefault(code => string.Equals(code, detected, StringComparison.OrdinalIgnoreCase))
                        ?? editions.FirstOrDefault(code => string.Equals(code, detected?.Split('-')[0], StringComparison.OrdinalIgnoreCase));
                    if (editionCode is null)
                    {
                        return (HttpStatusCode.OK, []);
                    }
                }
                else
                {
                    editionCode = editions.Contains("en") ? "en" : editions[0];
                }
            }

            var edition = Uri.EscapeDataString(editionCode);
            var language = edition == "simple" ? "en" : edition;
            var path = $"v1/{edition}/word/{Uri.EscapeDataString(word)}/definitions?lang={language}";
            if (GetEndpoint(settings.Translation.DictionaryBaseUrl, path) is not { } endpoint)
            {
                return (HttpStatusCode.ServiceUnavailable, null);
            }

            using var client = httpClientFactory.CreateClient("Dictionary");
            using var response = await client.GetAsync(endpoint, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode switch
                {
                    HttpStatusCode.NotFound => (HttpStatusCode.OK, []),
                    HttpStatusCode.TooManyRequests => (HttpStatusCode.TooManyRequests, null),
                    _ => (HttpStatusCode.BadGateway, null),
                };
            }

            var result = await response.Content.ReadFromJsonAsync<DictionaryResponse>(cancellationToken);
            if (result?.Definitions is not { } definitions)
            {
                return (HttpStatusCode.BadGateway, null);
            }

            var meanings = definitions
                .SelectMany(entry => (entry.Senses ?? [])
                    .SelectMany(sense => sense.Glosses ?? [])
                    .Where(gloss => !string.IsNullOrWhiteSpace(gloss))
                    .Select(gloss => new WordMeaning(entry.Pos, gloss)))
                .DistinctBy(meaning => (meaning.PartOfSpeech, meaning.Definition))
                .Take(3)
                .ToArray();
            return (HttpStatusCode.OK, meanings);
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return (HttpStatusCode.ServiceUnavailable, null);
        }
    }

    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException ||
        (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static Uri? GetEndpoint(string? baseUrl, string path)
    {
        var url = baseUrl?.TrimEnd('/');
        return Uri.TryCreate(url + "/" + path, UriKind.Absolute, out var endpoint) &&
            endpoint.Scheme is "http" or "https" ? endpoint : null;
    }

    private async Task<string?> DetectLanguageAsync(Uri endpoint, string word, CancellationToken cancellationToken)
    {
        using var client = this.CreateClient();
        var payload = new
        {
            q = word,
            api_key = settings.Translation.ApiKey ?? string.Empty,
        };
        using var response = await client.PostAsJsonAsync(endpoint, payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        var candidates = await response.Content.ReadFromJsonAsync<LanguageDetection[]>(cancellationToken);
        return candidates?.Where(candidate => !string.IsNullOrWhiteSpace(candidate.Language))
            .MaxBy(candidate => candidate.Confidence)?.Language;
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        return client;
    }
}
