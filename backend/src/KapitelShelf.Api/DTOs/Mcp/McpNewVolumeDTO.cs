// <copyright file="McpNewVolumeDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A new volume of a watched series, as shown to an AI assistant.
/// </summary>
/// <param name="Title">The title.</param>
/// <param name="Authors">The names of the authors.</param>
/// <param name="SeriesNumber">The volume in the series.</param>
/// <param name="ReleaseDate">The release date, which can be in the future.</param>
/// <param name="Url">Where the volume was found.</param>
public record McpNewVolumeDTO(
    string Title,
    IReadOnlyList<string> Authors,
    [property: Description("The volume in the series, or 0 if it is not known.")] int SeriesNumber = 0,
    [property: Description("The release date, which can be in the future.")] DateOnly? ReleaseDate = null,
    [property: Description("Where the volume was found.")] string? Url = null);
