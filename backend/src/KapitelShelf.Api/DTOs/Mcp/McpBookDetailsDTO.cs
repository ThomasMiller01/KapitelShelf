// <copyright file="McpBookDetailsDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// The details of a book, as shown to an AI assistant.
/// </summary>
/// <param name="Book">The book.</param>
/// <param name="Description">The description.</param>
/// <param name="Location">Where the book is, for example Physical or Kindle.</param>
/// <param name="AverageRating">The average rating of all profiles, from 1 to 10.</param>
/// <param name="OwnRating">The rating of the profile of the access token, from 1 to 10.</param>
/// <param name="OwnNotes">The notes of the profile of the access token.</param>
/// <param name="InLibrary">Whether the book is in the library of the profile of the access token.</param>
public record McpBookDetailsDTO(
    McpBookDTO Book,
    string Description,
    string? Location,
    int? AverageRating,
    int? OwnRating,
    string? OwnNotes,
    bool InLibrary);
