// <copyright file="ImportErrorReasonDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// The reason why a file could not be imported.
/// </summary>
public enum ImportErrorReasonDTO
{
    /// <summary>
    /// Any other error, e.g. the file is corrupt.
    /// </summary>
    Other = 0,

    /// <summary>
    /// The book already exists with a different file or author, the file can be used for the existing book.
    /// </summary>
    DifferentFile = 1,

    /// <summary>
    /// The book already exists with another location, e.g. as a physical book.
    /// </summary>
    OtherLocation = 2,

    /// <summary>
    /// The book already exists multiple times.
    /// </summary>
    MultipleBooks = 3,
}
