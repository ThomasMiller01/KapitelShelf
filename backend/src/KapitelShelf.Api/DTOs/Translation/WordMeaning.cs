// <copyright file="WordMeaning.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A dictionary definition.
/// </summary>
/// <param name="partOfSpeech">The part of speech.</param>
/// <param name="definition">The definition text.</param>
public sealed class WordMeaning(string? partOfSpeech, string definition)
{
    /// <summary>
    /// Gets the part of speech, if supplied.
    /// </summary>
    public string? PartOfSpeech { get; } = partOfSpeech;

    /// <summary>
    /// Gets the definition text.
    /// </summary>
    public string Definition { get; } = definition;
}
