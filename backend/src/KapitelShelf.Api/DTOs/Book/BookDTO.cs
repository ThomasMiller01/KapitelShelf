// <copyright file="BookDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Category;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.DTOs.Series;
using KapitelShelf.Api.DTOs.Tag;
using KapitelShelf.Api.DTOs.User;

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// The book dto.
/// </summary>
public class BookDTO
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
    /// Gets or sets the series.
    /// </summary>
    public virtual SeriesDTO? Series { get; set; }

    /// <summary>
    /// Gets or sets the series number.
    /// </summary>
    public int SeriesNumber { get; set; }

    /// <summary>
    /// Gets or sets the authors in their display order, the first one is the main author.
    /// </summary>
    public IList<AuthorDTO> Authors { get; set; } = [];

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    public IList<CategoryDTO> Categories { get; set; } = [];

    /// <summary>
    /// Gets or sets the tags.
    /// </summary>
    public IList<TagDTO> Tags { get; set; } = [];

    /// <summary>
    /// Gets or sets the cover.
    /// </summary>
    public FileInfoDTO? Cover { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    public LocationDTO? Location { get; set; }

    /// <summary>
    /// Gets the rating.
    /// </summary>
    [Range(1, 10)]
    public int? Rating
    {
        get
        {
            var ratings = this.UserMetadata
                .Where(x => x.Rating.HasValue)
                .Select(x => x.Rating)
                .ToList();

            if (ratings.Count == 0)
            {
                return null;
            }

            var average = ratings.Average(x => x!.Value);
            return (int)Math.Round(average, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// Gets or sets the user metadata.
    /// </summary>
    public IList<UserBookMetadataDTO> UserMetadata { get; set; } = [];

    /// <summary>
    /// Gets or sets the profiles that have the series of this book in their library.
    /// Only set when a single book is requested.
    /// </summary>
    public IList<UserDTO> Libraries { get; set; } = [];
}
