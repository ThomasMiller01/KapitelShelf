// <copyright file="BookEditDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;
using System.Text.Json.Serialization;

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// A change to one or more books. Everything that is null stays as it is.
/// </summary>
/// <param name="BookIds">The ids of the books.</param>
/// <param name="AddTags">The tags to add.</param>
/// <param name="RemoveTags">The tags to remove.</param>
/// <param name="AddCategories">The categories to add.</param>
/// <param name="RemoveCategories">The categories to remove.</param>
/// <param name="Authors">All authors in their order.</param>
/// <param name="SeriesName">The series to move the books to.</param>
/// <param name="SeriesNumber">The volume in the series.</param>
/// <param name="Title">The title.</param>
/// <param name="Description">The description.</param>
/// <param name="ReleaseDate">The release date.</param>
/// <param name="PageCount">The number of pages.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record BookEditDTO(
    [property: Description("The ids of the books that get this change.")] IReadOnlyList<string> BookIds,
    [property: Description("Tags to add. Existing tags are kept.")] IReadOnlyList<string>? AddTags = null,
    [property: Description("Tags to remove.")] IReadOnlyList<string>? RemoveTags = null,
    [property: Description("Categories to add. Existing categories are kept.")] IReadOnlyList<string>? AddCategories = null,
    [property: Description("Categories to remove.")] IReadOnlyList<string>? RemoveCategories = null,
    [property: Description("The full names of all authors, with the main author first. Replaces the existing authors.")] IReadOnlyList<string>? Authors = null,
    [property: Description("Move the books to the series with this name.")] string? SeriesName = null,
    [property: Description("The volume in the series, or 0 if it is not known. Only for a single book.")] int? SeriesNumber = null,
    [property: Description("Only for a single book.")] string? Title = null,
    [property: Description("Only for a single book.")] string? Description = null,
    DateOnly? ReleaseDate = null,
    int? PageCount = null);
