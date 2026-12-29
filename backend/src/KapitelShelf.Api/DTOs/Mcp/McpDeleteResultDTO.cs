// <copyright file="McpDeleteResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The result of deleting items, as shown to an AI assistant.
/// </summary>
/// <param name="Deleted">Whether the items were deleted.</param>
/// <param name="Message">What happened, and what to do next.</param>
/// <param name="Names">The names of the items.</param>
/// <param name="DeletedBooks">The number of books that are deleted.</param>
/// <param name="ConfirmationCode">The code to confirm the deletion.</param>
public record McpDeleteResultDTO(
    [property: Description("If false, nothing was deleted.")] bool Deleted,
    [property: Description("What happened, and what to do next.")] string Message,
    [property: Description("The names of the items to delete.")] IReadOnlyList<string> Names,
    [property: Description("The number of books that are deleted together with their files.")] int DeletedBooks,
    [property: Description("Only pass it back after the user agreed to delete exactly these items.")] string? ConfirmationCode = null);
