// <copyright file="McpItemDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A series, author, category or tag, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name.</param>
/// <param name="TotalBooks">The number of books.</param>
public record McpItemDTO(Guid Id, string Name, int? TotalBooks);
