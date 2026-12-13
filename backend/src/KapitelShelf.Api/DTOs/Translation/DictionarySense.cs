// <copyright file="DictionarySense.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A sense provided by WiktApi.
/// </summary>
internal sealed class DictionarySense
{
    /// <summary>
    /// Gets the definitions for this sense.
    /// </summary>
    public string[]? Glosses { get; init; }
}
