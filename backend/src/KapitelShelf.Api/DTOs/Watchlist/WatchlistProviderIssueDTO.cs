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
public sealed record WatchlistProviderIssueDTO(string Provider, string Outcome, DateTimeOffset? RetryAt);
