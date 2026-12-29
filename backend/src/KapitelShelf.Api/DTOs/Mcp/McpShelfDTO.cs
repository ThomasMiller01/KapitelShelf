// <copyright file="McpShelfDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A shelf, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Name">The name.</param>
/// <param name="Description">The description.</param>
/// <param name="Owner">The name of the profile that owns the shelf.</param>
/// <param name="TotalSeries">The number of series.</param>
public record McpShelfDTO(Guid Id, string Name, string? Description, string Owner, int TotalSeries);
