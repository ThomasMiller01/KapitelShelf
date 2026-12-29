// <copyright file="MissingMetadataDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json.Serialization;

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// The metadata that a book can be missing.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<MissingMetadataDTO>))]
public enum MissingMetadataDTO
{
    /// <summary>
    /// The book has no category.
    /// </summary>
    Category,

    /// <summary>
    /// The book has no tag.
    /// </summary>
    Tag,

    /// <summary>
    /// The book has no author.
    /// </summary>
    Author,

    /// <summary>
    /// The book has no description.
    /// </summary>
    Description,

    /// <summary>
    /// The book has no cover.
    /// </summary>
    Cover,

    /// <summary>
    /// The book has no release date.
    /// </summary>
    ReleaseDate,

    /// <summary>
    /// The book has no page number.
    /// </summary>
    PageNumber,
}
