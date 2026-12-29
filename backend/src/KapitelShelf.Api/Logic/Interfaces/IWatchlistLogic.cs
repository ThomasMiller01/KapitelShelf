// <copyright file="IWatchlistLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Watchlist;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// The watchlist logic interface.
/// </summary>
public interface IWatchlistLogic
{
    /// <summary>Gets provider issues shared by sequential watchlist runs.</summary>
    List<WatchlistProviderIssueDTO> ProviderIssues { get; }

    /// <summary>
    /// Get the series watchlists for a user.
    /// </summary>
    /// <param name="userId">The id of the user.</param>
    /// <returns>The list of watchlists.</returns>
    Task<List<WatchlistDTO>> GetWatchlistAsync(Guid userId);

    /// <summary>
    /// Check if the series is on the watchlist.
    /// </summary>
    /// <param name="seriesId">The id of the series.</param>
    /// <param name="userId">The id of the user.</param>
    /// <returns>true, if the series is on the watchlist, otherwise false.</returns>
    Task<bool> IsOnWatchlist(Guid seriesId, Guid userId);

    /// <summary>
    /// Add the series to the watchlist of a user.
    /// </summary>
    /// <param name="seriesId">The id of the series.</param>
    /// <param name="userId">The id of the user.</param>
    /// <returns>The new watchlist dto.</returns>
    Task<WatchlistDTO?> AddToWatchlist(Guid seriesId, Guid userId);

    /// <summary>
    /// Remove the series from the watchlist of a user.
    /// </summary>
    /// <param name="seriesId">The id of the series.</param>
    /// <param name="userId">The id of the user.</param>
    /// <returns>The new watchlist dto.</returns>
    Task<WatchlistDTO?> RemoveFromWatchlist(Guid seriesId, Guid userId);

    /// <summary>Check one shared series and merge usable results.</summary>
    /// <param name="seriesId">The watched series.</param>
    /// <param name="issues">Providers already unavailable during this refresh.</param>
    /// <param name="reportProgress">Report the current series percentage.</param>
    /// <param name="token">Task cancellation.</param>
    /// <returns>A new provider issue, if any.</returns>
    Task<WatchlistProviderIssueDTO?> UpdateWatchlist(Guid seriesId, IReadOnlyList<WatchlistProviderIssueDTO> issues, Action<int> reportProgress, CancellationToken token);

    /// <summary>
    /// Add a watchlist result to the library.
    /// </summary>
    /// <param name="resultId">The watchlist result id.</param>
    /// <param name="userId">The profile whose library receives the book.</param>
    /// <returns>The added book and whether it already existed.</returns>
    Task<(BookDTO? Book, bool AlreadyExisted)> AddResultToLibrary(Guid resultId, Guid? userId = null);
}
