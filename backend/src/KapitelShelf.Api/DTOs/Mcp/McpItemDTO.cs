// <copyright file="McpItemDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A series, author, category or tag, as shown to an AI assistant.
/// </summary>
/// <param name="Name">The name.</param>
/// <param name="TotalBooks">The number of books.</param>
/// <param name="Id">The id, or null if no tool needs it.</param>
public record McpItemDTO(
    string Name,
    [property: Description("The number of books in KapitelShelf, including books outside of the library of the user.")] int? TotalBooks = null,
    Guid? Id = null);
