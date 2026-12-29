// <copyright file="McpPageDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// One page of a list, as shown to an AI assistant.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The items of this page.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="TotalPages">The number of pages.</param>
/// <param name="TotalCount">The number of items on all pages.</param>
/// <param name="Hint">What to try next, if nothing was found.</param>
public record McpPageDTO<T>(
    IReadOnlyList<T> Items,
    int Page,
    int TotalPages,
    [property: Description("The number of items on all pages.")] int TotalCount,
    [property: Description("What to try next, if nothing was found.")] string? Hint = null);
