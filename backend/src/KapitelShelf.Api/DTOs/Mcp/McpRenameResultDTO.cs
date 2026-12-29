// <copyright file="McpRenameResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The result of renaming an item, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="OldName">The old name.</param>
/// <param name="NewName">The new name.</param>
/// <param name="TotalBooks">The number of books.</param>
public record McpRenameResultDTO(
    Guid Id,
    string OldName,
    string NewName,
    [property: Description("The number of books that show the new name.")] int TotalBooks);
