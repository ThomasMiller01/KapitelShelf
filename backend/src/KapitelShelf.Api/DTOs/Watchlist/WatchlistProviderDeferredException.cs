// <copyright file="WatchlistProviderDeferredException.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Watchlist;

internal sealed class WatchlistProviderDeferredException(DateTimeOffset retryAt)
    : Exception("The watchlist provider requested a cooldown.")
{
    public DateTimeOffset RetryAt { get; } = retryAt;
}
