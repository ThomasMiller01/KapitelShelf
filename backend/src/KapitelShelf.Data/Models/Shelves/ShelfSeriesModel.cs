// <copyright file="ShelfSeriesModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models.Shelves;

/// <summary>
/// The shelf series model.
/// </summary>
public class ShelfSeriesModel
{
    /// <summary>
    /// Gets or sets the shelf id.
    /// </summary>
    public Guid ShelfId { get; set; }

    /// <summary>
    /// Gets or sets the shelf.
    /// </summary>
    public virtual ShelfModel Shelf { get; set; } = null!;

    /// <summary>
    /// Gets or sets the series id.
    /// </summary>
    public Guid SeriesId { get; set; }

    /// <summary>
    /// Gets or sets the series.
    /// </summary>
    public virtual SeriesModel Series { get; set; } = null!;

    /// <summary>
    /// Gets or sets the position on the shelf. Positions can have gaps, only their order matters.
    /// </summary>
    public int Position { get; set; }
}
