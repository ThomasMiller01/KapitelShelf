// <copyright file="McpDeleteTypeDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json.Serialization;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The data that an AI assistant can delete.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<McpDeleteTypeDTO>))]
public enum McpDeleteTypeDTO
{
    /// <summary>
    /// A book and its files.
    /// </summary>
    Book,

    /// <summary>
    /// A series and all its books.
    /// </summary>
    Series,

    /// <summary>
    /// An author. The books are kept.
    /// </summary>
    Author,

    /// <summary>
    /// A category. The books are kept.
    /// </summary>
    Category,

    /// <summary>
    /// A tag. The books are kept.
    /// </summary>
    Tag,

    /// <summary>
    /// A shelf of the profile. The series are kept.
    /// </summary>
    Shelf,
}
