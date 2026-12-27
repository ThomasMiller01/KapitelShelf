// <copyright file="DuplicateHandlingDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// What to do with an imported file, when its book already exists with another file.
/// </summary>
public enum DuplicateHandlingDTO
{
    /// <summary>
    /// Keep the existing book as it is and don't import the file.
    /// </summary>
    KeepExisting = 0,

    /// <summary>
    /// Replace the file of the existing book.
    /// </summary>
    ReplaceFile = 1,

    /// <summary>
    /// Import the file as a new book.
    /// </summary>
    CreateNew = 2,
}
