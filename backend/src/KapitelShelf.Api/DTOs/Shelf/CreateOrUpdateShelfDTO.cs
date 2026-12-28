// <copyright file="CreateOrUpdateShelfDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Shelf;

/// <summary>
/// The create or update shelf dto.
/// </summary>
public class CreateOrUpdateShelfDTO
{
    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }
}
