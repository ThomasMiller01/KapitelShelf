// <copyright file="McpItemTypeDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json.Serialization;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The metadata that can be renamed and merged.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<McpItemTypeDTO>))]
public enum McpItemTypeDTO
{
    /// <summary>
    /// A series.
    /// </summary>
    Series,

    /// <summary>
    /// An author.
    /// </summary>
    Author,

    /// <summary>
    /// A category.
    /// </summary>
    Category,

    /// <summary>
    /// A tag.
    /// </summary>
    Tag,
}
