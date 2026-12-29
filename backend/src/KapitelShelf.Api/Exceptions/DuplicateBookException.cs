// <copyright file="DuplicateBookException.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.Resources;

namespace KapitelShelf.Api.Logic.Exceptions;

/// <summary>
/// Thrown when a book already exists.
/// </summary>
/// <param name="existingBooks">The existing books with the same title or location.</param>
/// <param name="match">The existing book that is meant, or null if it is unclear.</param>
public class DuplicateBookException(IReadOnlyList<BookDTO> existingBooks, BookDTO? match) : InvalidOperationException(StaticConstants.DuplicateExceptionKey)
{
    /// <summary>
    /// Gets the existing books with the same title or location.
    /// </summary>
    public IReadOnlyList<BookDTO> ExistingBooks { get; } = existingBooks;

    /// <summary>
    /// Gets the existing book that is meant.
    /// It is null if the authors differ or if several books match.
    /// </summary>
    public BookDTO? Match { get; } = match;
}
