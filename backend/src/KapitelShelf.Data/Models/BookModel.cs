// <copyright file="BookModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.User;

namespace KapitelShelf.Data.Models;

/// <summary>
/// The book model.
/// </summary>
public class BookModel
{
    /// <summary>
    /// Gets or sets the book id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    public string Title { get; set; } = null!;

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; } = null!;

    /// <summary>
    /// Gets or sets the release date.
    /// </summary>
    public DateTime? ReleaseDate { get; set; }

    /// <summary>
    /// Gets or sets the page number.
    /// </summary>
    public int? PageNumber { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the page number is only an estimate.
    /// </summary>
    public bool IsPageNumberEstimated { get; set; }

    /// <summary>
    /// Gets or sets the series id.
    /// </summary>
    public Guid SeriesId { get; set; }

    /// <summary>
    /// Gets or sets the series.
    /// </summary>
    public virtual SeriesModel? Series { get; set; }

    /// <summary>
    /// Gets or sets the series number.
    /// </summary>
    public int SeriesNumber { get; set; } = 0;

    /// <summary>
    /// Gets or sets the creation time.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the update time.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the authors.
    /// </summary>
    public virtual ICollection<BookAuthorModel> Authors { get; set; } = [];

    /// <summary>
    /// Gets or sets the cover.
    /// </summary>
    public virtual FileInfoModel? Cover { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    public virtual LocationModel? Location { get; set; }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    public virtual ICollection<BookCategoryModel> Categories { get; set; } = [];

    /// <summary>
    /// Gets or sets the tags.
    /// </summary>
    public virtual ICollection<BookTagModel> Tags { get; set; } = [];

    /// <summary>
    /// Gets or sets the user ratings.
    /// </summary>
    public virtual ICollection<UserBookMetadataModel> UserMetadata { get; set; } = [];
}
