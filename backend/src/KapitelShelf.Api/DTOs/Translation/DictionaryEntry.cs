// <copyright file="DictionaryEntry.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A WiktApi entry for a part of speech.
/// </summary>
internal sealed class DictionaryEntry
{
    /// <summary>
    /// Gets the part of speech.
    /// </summary>
    public string? Pos { get; init; }

    /// <summary>
    /// Gets the senses for this entry.
    /// </summary>
    public DictionarySense[]? Senses { get; init; }
}
