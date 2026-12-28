// <copyright file="ShelfMemberModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.User;

namespace KapitelShelf.Data.Models.Shelves;

/// <summary>
/// The shelf member model.
/// </summary>
public class ShelfMemberModel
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
    /// Gets or sets the user id.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the user.
    /// </summary>
    public virtual UserModel User { get; set; } = null!;
}
