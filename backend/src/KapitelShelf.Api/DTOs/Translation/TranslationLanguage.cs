// <copyright file="TranslationLanguage.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A language offered by LibreTranslate.
/// </summary>
/// <param name="code">The language code.</param>
/// <param name="name">The display name.</param>
/// <param name="targets">The supported target codes.</param>
public sealed class TranslationLanguage(string code, string name, string[] targets)
{
    /// <summary>
    /// Gets the language code.
    /// </summary>
    public string Code { get; } = code;

    /// <summary>
    /// Gets the display name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// Gets the supported target codes.
    /// </summary>
    public string[] Targets { get; } = targets;
}
