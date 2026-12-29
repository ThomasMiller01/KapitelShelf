// <copyright file="McpMergeResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The result of a merge, as shown to an AI assistant.
/// </summary>
/// <param name="Preview">Whether nothing was saved.</param>
/// <param name="Target">The item that is kept.</param>
/// <param name="Removed">The items that are merged into the target.</param>
/// <param name="ChangedBooks">The number of books that change.</param>
/// <param name="ExampleTitles">The titles of some of these books.</param>
public record McpMergeResultDTO(
    [property: Description("If true, nothing was saved.")] bool Preview,
    [property: Description("The item that is kept, with its number of books after the merge.")] McpItemDTO Target,
    [property: Description("The items that are merged into the target, with their number of books before the merge.")] IReadOnlyList<McpItemDTO> Removed,
    int ChangedBooks,
    [property: Description("The titles of some of the changed books.")] IReadOnlyList<string> ExampleTitles);
