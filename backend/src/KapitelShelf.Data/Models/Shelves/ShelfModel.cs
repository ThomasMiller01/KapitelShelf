// <copyright file="ShelfModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.User;

namespace KapitelShelf.Data.Models.Shelves;

/// <summary>
/// The shelf model.
/// </summary>
public class ShelfModel
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the id of the user that owns this shelf.
    /// </summary>
    public Guid OwnerId { get; set; }

    /// <summary>
    /// Gets or sets the user that owns this shelf.
    /// </summary>
    public virtual UserModel Owner { get; set; } = null!;

    /// <summary>
    /// Gets or sets the series.
    /// </summary>
    public virtual ICollection<ShelfSeriesModel> Series { get; set; } = [];

    /// <summary>
    /// Gets or sets the users this shelf is shared with, without the owner.
    /// </summary>
    public virtual ICollection<ShelfMemberModel> Members { get; set; } = [];
}
