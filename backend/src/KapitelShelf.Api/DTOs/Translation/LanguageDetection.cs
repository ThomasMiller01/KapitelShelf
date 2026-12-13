// <copyright file="LanguageDetection.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A language candidate returned by LibreTranslate.
/// </summary>
internal sealed class LanguageDetection
{
    /// <summary>
    /// Gets the language code.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the confidence score.
    /// </summary>
    public double Confidence { get; init; }
}
