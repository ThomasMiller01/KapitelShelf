// <copyright file="WatchlistProviderIssueDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Watchlist;

/// <summary>
/// A provider that failed or deferred work during a refresh.
/// </summary>
/// <param name="Provider">The provider name.</param>
/// <param name="Outcome">The provider outcome.</param>
/// <param name="RetryAt">The earliest retry time, if known.</param>
/// <param name="Reason">A user-facing explanation of the failure.</param>
public sealed record WatchlistProviderIssueDTO(string Provider, string Outcome, DateTimeOffset? RetryAt, string? Reason = null)
{
    internal static WatchlistProviderIssueDTO Failed(string provider, Exception exception) =>
        new(provider, "failed", null, exception switch
        {
            InvalidDataException => exception.Message,
            HttpRequestException { StatusCode: { } status } => $"Provider returned HTTP {(int)status}.",
            HttpRequestException => "Could not reach the provider.",
            TimeoutException or TaskCanceledException => "The request timed out.",
            _ => $"Unexpected {exception.GetType().Name}. See the server logs for details.",
        });
}
