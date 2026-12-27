// <copyright file="BookAuthorModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models;

/// <summary>
/// The bookauthor model.
/// </summary>
public class BookAuthorModel
{
    /// <summary>
    /// Gets or sets the book id.
    /// </summary>
    public Guid BookId { get; set; }

    /// <summary>
    /// Gets or sets the book.
    /// </summary>
    public BookModel Book { get; set; } = null!;

    /// <summary>
    /// Gets or sets the author id.
    /// </summary>
    public Guid AuthorId { get; set; }

    /// <summary>
    /// Gets or sets the author.
    /// </summary>
    public AuthorModel Author { get; set; } = null!;

    /// <summary>
    /// Gets or sets the position of the author, the lowest position is the main author of the book.
    /// </summary>
    public int Position { get; set; }
}
