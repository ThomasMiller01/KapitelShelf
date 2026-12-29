// <copyright file="ImportBookDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// The import book dto.
/// </summary>
public class ImportBookDTO
{
    /// <summary>
    /// Gets or sets the book id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the book title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the book already existed and was only added to the library.
    /// </summary>
    public bool AlreadyExisted { get; set; }
}
