// <copyright file="ShelfDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.User;

namespace KapitelShelf.Api.DTOs.Shelf;

/// <summary>
/// The shelf dto.
/// </summary>
public class ShelfDTO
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
    /// Gets or sets the owner.
    /// </summary>
    public UserDTO Owner { get; set; } = null!;

    /// <summary>
    /// Gets or sets the users this shelf is shared with, without the owner.
    /// </summary>
    public IList<UserDTO> Members { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of series on this shelf.
    /// </summary>
    public int TotalSeries { get; set; }

    /// <summary>
    /// Gets or sets the last volumes with a cover of the first series.
    /// </summary>
    public IList<BookDTO> CoverBooks { get; set; } = [];
}
