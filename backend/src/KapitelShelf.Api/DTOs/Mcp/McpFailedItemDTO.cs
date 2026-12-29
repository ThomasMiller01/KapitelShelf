// <copyright file="McpFailedItemDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// An item that could not be changed, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id, as sent by the assistant.</param>
/// <param name="Error">Why it failed.</param>
public record McpFailedItemDTO(string Id, string Error);
