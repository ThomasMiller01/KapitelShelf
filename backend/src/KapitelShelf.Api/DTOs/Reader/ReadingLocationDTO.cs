// <copyright file="ReadingLocationDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Reader;

/// <summary>
/// The reading location dto.
/// </summary>
public class ReadingLocationDTO
{
    /// <summary>
    /// Gets or sets the current section.
    /// </summary>
    public int CurrentSection { get; set; }

    /// <summary>
    /// Gets or sets the legacy page within the reading section. Use contentOffset for new reading positions.
    /// </summary>
    [Obsolete("Use ContentOffset instead.", false)]
    public int CurrentPage { get; set; }

    /// <summary>
    /// Gets or sets the content offset within the reading section.
    /// </summary>
    public int? ContentOffset { get; set; }
}
