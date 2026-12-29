// <copyright file="McpDuplicatesDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// Items with nearly the same name, as shown to an AI assistant.
/// </summary>
/// <param name="Items">The items, with the most books first.</param>
public record McpDuplicatesDTO(IReadOnlyList<McpItemDTO> Items);
