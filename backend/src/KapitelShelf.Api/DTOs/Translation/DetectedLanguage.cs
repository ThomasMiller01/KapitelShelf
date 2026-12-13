// <copyright file="DetectedLanguage.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// Information about the automatically detected source language.
/// </summary>
/// <param name="language">The detected language code.</param>
public sealed class DetectedLanguage(string language)
{
    /// <summary>
    /// Gets the detected language code.
    /// </summary>
    public string Language { get; } = language;
}
