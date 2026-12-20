// <copyright file="WatchlistScrapeResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.Watchlists;

namespace KapitelShelf.Api.DTOs.Watchlist;

/// <summary>
/// The usable data and any issue from checking one series.
/// </summary>
/// <param name="ProviderSeriesId">The discovered provider series.</param>
/// <param name="Volumes">Volumes with usable details.</param>
/// <param name="Issue">Why the check could not finish, if applicable.</param>
public sealed record WatchlistScrapeResultDTO(
    string? ProviderSeriesId,
    IReadOnlyList<WatchlistResultModel> Volumes,
    WatchlistProviderIssueDTO? Issue = null);
