// <copyright file="BookEditsResultDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// The result of editing books.
/// </summary>
/// <param name="Preview">Whether nothing was saved.</param>
/// <param name="Succeeded">The books that were edited.</param>
/// <param name="Failed">The books that were not edited.</param>
/// <param name="Created">The metadata that did not exist before.</param>
/// <param name="RemovedSeries">The series that have no books left.</param>
public record BookEditsResultDTO(
    [property: Description("If true, nothing was saved.")] bool Preview,
    IReadOnlyList<EditedBookDTO> Succeeded,
    [property: Description("Books that were not changed, and why.")] IReadOnlyList<FailedBookEditDTO> Failed,
    [property: Description("Series, authors, categories and tags that did not exist before. Check them for typos and unwanted variants of existing names.")] IReadOnlyList<string> Created,
    [property: Description("Series that have no books left. They are removed, also from shelves and watchlists.")] IReadOnlyList<string> RemovedSeries);
