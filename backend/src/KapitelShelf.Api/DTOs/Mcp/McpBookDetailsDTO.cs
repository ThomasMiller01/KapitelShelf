// <copyright file="McpBookDetailsDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The details of a book, as shown to an AI assistant.
/// </summary>
/// <param name="Book">The book.</param>
/// <param name="Description">The description.</param>
/// <param name="InLibrary">Whether the book is in the library of the profile of the access token.</param>
/// <param name="Location">Where the book is, for example Physical or Kindle.</param>
/// <param name="OwnNotes">The notes of the profile of the access token.</param>
/// <param name="Url">The page of the book in KapitelShelf.</param>
public record McpBookDetailsDTO(
    McpBookDTO Book,
    string Description,
    [property: Description("Whether the book is in the library of the user.")] bool InLibrary,
    [property: Description("Where the user finds the book, for example Physical or Kindle.")] string? Location = null,
    [property: Description("The personal notes of the user.")] string? OwnNotes = null,
    [property: Description("The page of the book in KapitelShelf, to link it for the user.")] string? Url = null);
