// <copyright file="DictionaryResponse.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// The definition response from WiktApi.
/// </summary>
internal sealed class DictionaryResponse
{
    /// <summary>
    /// Gets the matching dictionary entries.
    /// </summary>
    public DictionaryEntry[]? Definitions { get; init; }
}
