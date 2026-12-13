// <copyright file="TranslationResult.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// The translation returned by the provider.
/// </summary>
/// <param name="translatedText">The translated text.</param>
/// <param name="detectedLanguage">The detected source language, when available.</param>
public sealed class TranslationResult(string translatedText, DetectedLanguage? detectedLanguage)
{
    /// <summary>
    /// Gets the translated text.
    /// </summary>
    public string TranslatedText { get; } = translatedText;

    /// <summary>
    /// Gets the detected source language, when available.
    /// </summary>
    public DetectedLanguage? DetectedLanguage { get; } = detectedLanguage;
}
