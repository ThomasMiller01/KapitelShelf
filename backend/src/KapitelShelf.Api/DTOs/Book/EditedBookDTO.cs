// <copyright file="EditedBookDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// An edited book.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Title">The title after the change.</param>
/// <param name="Changes">What changed.</param>
public record EditedBookDTO(
    Guid Id,
    string Title,
    [property: Description("What changed. Empty if the book already had these values.")] IReadOnlyList<string> Changes);
