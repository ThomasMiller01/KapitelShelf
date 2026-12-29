// <copyright file="SeriesDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.User;

namespace KapitelShelf.Api.DTOs.Series;

/// <summary>
/// The series dto.
/// </summary>
public class SeriesDTO
{
    /// <summary>
    /// Gets or sets the series id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the creation time.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the update time.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets the last volume of this series.
    /// </summary>
    public BookDTO? LastVolume { get; set; } = null!;

    /// <summary>
    /// Gets or sets the total number of books.
    /// </summary>
    public int? TotalBooks { get; set; }

    /// <summary>
    /// Gets or sets the custom rating.
    /// </summary>
    [Range(1, 10)]
    public int? Rating { get; set; }

    /// <summary>
    /// Gets or sets the calculated rating.
    /// </summary>
    [Range(1, 10)]
    public int? CalculatedRating { get; set; }

    /// <summary>
    /// Gets or sets the profiles that have this series in their library.
    /// Only set when a single series is requested.
    /// </summary>
    public IList<UserDTO> Libraries { get; set; } = [];
}
