// <copyright file="IShelvesLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Shelf;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// The shelves logic interface. Shelves, that a user neither owns nor is a member of, are treated as not existing.
/// </summary>
public interface IShelvesLogic
{
    /// <summary>
    /// Get the own and shared shelves of a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="seriesId">Only get the shelves this series is on.</param>
    /// <returns>The shelves.</returns>
    Task<List<ShelfDTO>> GetShelvesAsync(Guid userId, Guid? seriesId = null);

    /// <summary>
    /// Get a shelf by its id.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>The shelf, or null if it was not found.</returns>
    Task<ShelfDTO?> GetShelfByIdAsync(Guid shelfId, Guid userId);

    /// <summary>
    /// Create a shelf.
    /// </summary>
    /// <param name="userId">The id of the user that owns the shelf.</param>
    /// <param name="shelf">The shelf to create.</param>
    /// <returns>The created shelf, or null if the user was not found.</returns>
    Task<ShelfDTO?> CreateShelfAsync(Guid userId, CreateOrUpdateShelfDTO shelf);

    /// <summary>
    /// Update a shelf, only allowed for its owner.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="shelf">The updated shelf.</param>
    /// <returns>The updated shelf, or null if it was not found.</returns>
    Task<ShelfDTO?> UpdateShelfAsync(Guid shelfId, Guid userId, CreateOrUpdateShelfDTO shelf);

    /// <summary>
    /// Delete a shelf but not its series, only allowed for its owner.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <returns>false if the shelf was not found, otherwise true.</returns>
    Task<bool> DeleteShelfAsync(Guid shelfId, Guid userId);

    /// <summary>
    /// Get the series of a shelf in their order on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="page">The page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The series, or null if the shelf was not found.</returns>
    Task<PagedResult<SeriesDTO>?> GetSeriesAsync(Guid shelfId, Guid userId, int page, int pageSize);

    /// <summary>
    /// Add a series to the end of a shelf. Does nothing, if it is already on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <returns>false if the shelf or series was not found, otherwise true.</returns>
    Task<bool> AddSeriesAsync(Guid shelfId, Guid userId, Guid seriesId);

    /// <summary>
    /// Add and remove several series on a shelf at once. New series are added at the end.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The profile that accesses the shelf.</param>
    /// <param name="addSeriesIds">The series to add, in their order.</param>
    /// <param name="removeSeriesIds">The series to remove.</param>
    /// <param name="preview">Whether to only return the changes without saving them.</param>
    /// <returns>The changes, or null if the shelf was not found.</returns>
    Task<ShelfSeriesChangesDTO?> ChangeSeriesAsync(Guid shelfId, Guid userId, IReadOnlyCollection<Guid> addSeriesIds, IReadOnlyCollection<Guid> removeSeriesIds, bool preview = false);

    /// <summary>
    /// Remove a series from a shelf. Does nothing, if it is not on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <returns>false if the shelf was not found, otherwise true.</returns>
    Task<bool> RemoveSeriesAsync(Guid shelfId, Guid userId, Guid seriesId);

    /// <summary>
    /// Move a series to another position on the shelf.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="seriesId">The series id.</param>
    /// <param name="position">The new position, starting at 0. Too large positions move the series to the end.</param>
    /// <returns>false if the shelf was not found or the series is not on it, otherwise true.</returns>
    Task<bool> MoveSeriesAsync(Guid shelfId, Guid userId, Guid seriesId, int position);

    /// <summary>
    /// Share a shelf with another user and notify them, only allowed for its owner.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="memberId">The id of the user to share the shelf with.</param>
    /// <returns>false if the shelf or member was not found, otherwise true.</returns>
    Task<bool> AddMemberAsync(Guid shelfId, Guid userId, Guid memberId);

    /// <summary>
    /// Remove a member from a shelf. The owner can remove everyone, members can only remove themselves.
    /// </summary>
    /// <param name="shelfId">The shelf id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="memberId">The id of the member to remove.</param>
    /// <returns>false if the shelf was not found, otherwise true.</returns>
    Task<bool> RemoveMemberAsync(Guid shelfId, Guid userId, Guid memberId);
}
