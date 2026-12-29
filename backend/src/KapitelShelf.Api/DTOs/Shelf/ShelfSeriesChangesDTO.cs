// <copyright file="ShelfSeriesChangesDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Shelf;

/// <summary>
/// The changes to the series of a shelf.
/// </summary>
/// <param name="Added">The names of the added series.</param>
/// <param name="Removed">The names of the removed series.</param>
/// <param name="Unchanged">The names of the series that did not have to change.</param>
/// <param name="Unknown">The ids that do not belong to a series.</param>
public record ShelfSeriesChangesDTO(
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed,
    IReadOnlyList<string> Unchanged,
    IReadOnlyList<Guid> Unknown);
