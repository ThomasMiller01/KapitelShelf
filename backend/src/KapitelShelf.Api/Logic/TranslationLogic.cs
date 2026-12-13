// <copyright file="TranslationLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Text.Json;
using KapitelShelf.Api.DTOs.Translation;
using KapitelShelf.Api.Settings;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Translates text with the configured LibreTranslate instance.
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
        if (this.GetEndpoint("languages") is not { } endpoint)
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
        if (this.GetEndpoint("translate") is not { } endpoint)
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

    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException ||
        (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private Uri? GetEndpoint(string path)
    {
        var url = settings.Translation.BaseUrl?.TrimEnd('/');
        return Uri.TryCreate(url + "/" + path, UriKind.Absolute, out var endpoint) &&
            endpoint.Scheme is "http" or "https" ? endpoint : null;
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        return client;
    }
}
