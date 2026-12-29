// <copyright file="McpBookDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A book in a list, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Title">The title.</param>
/// <param name="Authors">The names of the authors.</param>
/// <param name="SeriesId">The id of the series.</param>
/// <param name="SeriesName">The name of the series, or null if it is not loaded.</param>
/// <param name="SeriesNumber">The volume in the series.</param>
/// <param name="ReleaseDate">The release date.</param>
/// <param name="PageNumber">The number of pages.</param>
/// <param name="Categories">The names of the categories.</param>
/// <param name="Tags">The names of the tags.</param>
public record McpBookDTO(
    Guid Id,
    string Title,
    IReadOnlyList<string> Authors,
    Guid? SeriesId,
    string? SeriesName,
    int SeriesNumber,
    DateTime? ReleaseDate,
    int? PageNumber,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> Tags);
