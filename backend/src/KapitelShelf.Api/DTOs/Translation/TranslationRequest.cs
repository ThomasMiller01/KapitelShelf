// <copyright file="TranslationRequest.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// The selected text and language pair.
/// </summary>
/// <param name="text">The text to translate.</param>
/// <param name="source">The source language code or auto.</param>
/// <param name="target">The target language code.</param>
public sealed class TranslationRequest(string text, string source, string target)
{
    /// <summary>
    /// Gets the text to translate.
    /// </summary>
    [Required]
    [StringLength(250)]
    public string Text { get; } = text;

    /// <summary>
    /// Gets the source language code or auto.
    /// </summary>
    [Required]
    [RegularExpression("^(auto|[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*)$")]
    [StringLength(32)]
    public string Source { get; } = source;

    /// <summary>
    /// Gets the target language code.
    /// </summary>
    [Required]
    [RegularExpression("^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*$")]
    [StringLength(32)]
    public string Target { get; } = target;
}
