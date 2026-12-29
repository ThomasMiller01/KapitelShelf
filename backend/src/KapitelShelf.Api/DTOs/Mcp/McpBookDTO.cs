// <copyright file="McpBookDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A book in a list, as shown to an AI assistant.
/// </summary>
/// <param name="Id">The id.</param>
/// <param name="Title">The title.</param>
/// <param name="Authors">The names of the authors.</param>
/// <param name="Categories">The names of the categories.</param>
/// <param name="Tags">The names of the tags.</param>
/// <param name="SeriesId">The id of the series.</param>
/// <param name="SeriesName">The name of the series.</param>
/// <param name="SeriesNumber">The volume in the series.</param>
/// <param name="ReleaseDate">The release date.</param>
/// <param name="PageCount">The number of pages.</param>
/// <param name="OwnRating">The rating of the profile of the access token.</param>
/// <param name="AverageRating">The average rating of all profiles.</param>
/// <param name="Description">The beginning of the description, if it was requested.</param>
public record McpBookDTO(
    Guid Id,
    string Title,
    IReadOnlyList<string> Authors,
    IReadOnlyList<string> Categories,
    IReadOnlyList<string> Tags,
    Guid? SeriesId = null,
    string? SeriesName = null,
    [property: Description("The volume in the series, or 0 if it is not known.")] int SeriesNumber = 0,
    DateOnly? ReleaseDate = null,
    int? PageCount = null,
    [property: Description("The rating of the user, from 1 to 10.")] int? OwnRating = null,
    [property: Description("The average rating of all users, from 1 to 10.")] int? AverageRating = null,
    [property: Description("The beginning of the description, only with includeDescriptions.")] string? Description = null);
