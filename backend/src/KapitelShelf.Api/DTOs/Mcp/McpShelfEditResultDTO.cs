// <copyright file="McpShelfEditResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The result of adding and removing series on a shelf, as shown to an AI assistant.
/// </summary>
/// <param name="Preview">Whether nothing was saved.</param>
/// <param name="Added">The names of the added series.</param>
/// <param name="Removed">The names of the removed series.</param>
/// <param name="Unchanged">The names of the series that did not have to change.</param>
/// <param name="Failed">The series that failed.</param>
public record McpShelfEditResultDTO(
    [property: Description("If true, nothing was saved.")] bool Preview,
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Removed,
    [property: Description("Series that already were on the shelf, or were not on it when removing them.")] IReadOnlyList<string> Unchanged,
    IReadOnlyList<McpFailedItemDTO> Failed);
