// <copyright file="TranslationSettings.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json.Serialization;

namespace KapitelShelf.Api.Settings;

/// <summary>
/// Settings for the translation and dictionary providers.
/// </summary>
public class TranslationSettings
{
    /// <summary>
    /// Gets or sets the base URL of the LibreTranslate instance.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the base URL of the self-hosted WiktApi instance.
    /// </summary>
    public string? DictionaryBaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the optional LibreTranslate API key.
    /// </summary>
    [JsonIgnore]
    public string? ApiKey { get; set; }
}
