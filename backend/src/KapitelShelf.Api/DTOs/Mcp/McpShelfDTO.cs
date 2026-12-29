// <copyright file="McpShelfDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A shelf, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name.</param>
/// <param name="Owner">The name of the profile that owns the shelf.</param>
/// <param name="TotalSeries">The number of series.</param>
/// <param name="Description">The description.</param>
public record McpShelfDTO(
    Guid Id,
    string Name,
    [property: Description("The name of the user who owns the shelf. Others share their shelves with the user.")] string Owner,
    int TotalSeries,
    string? Description = null);
