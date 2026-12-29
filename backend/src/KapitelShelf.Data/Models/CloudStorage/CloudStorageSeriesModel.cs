// <copyright file="CloudStorageSeriesModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models.CloudStorage;

/// <summary>
/// The cloud storage series model, a series that a storage already added to the libraries of its profiles.
/// It is not added again, so that a series removed from a library stays removed.
/// </summary>
public class CloudStorageSeriesModel
{
    /// <summary>
    /// Gets or sets the storage id.
    /// </summary>
    public Guid StorageId { get; set; }

    /// <summary>
    /// Gets or sets the storage.
    /// </summary>
    public virtual CloudStorageModel Storage { get; set; } = null!;

    /// <summary>
    /// Gets or sets the series id.
    /// </summary>
    public Guid SeriesId { get; set; }

    /// <summary>
    /// Gets or sets the series.
    /// </summary>
    public virtual SeriesModel Series { get; set; } = null!;
}
