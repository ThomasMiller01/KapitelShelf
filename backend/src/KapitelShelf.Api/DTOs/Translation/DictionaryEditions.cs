// <copyright file="DictionaryEditions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// The editions installed on the WiktApi instance.
/// </summary>
internal sealed class DictionaryEditions
{
    /// <summary>
    /// Gets the installed edition codes.
    /// </summary>
    public string[]? Editions { get; init; }
}
