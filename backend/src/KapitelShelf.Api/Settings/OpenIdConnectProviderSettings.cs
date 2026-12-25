// <copyright file="OpenIdConnectProviderSettings.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace KapitelShelf.Api.Settings;

/// <summary>
/// Settings for an external OpenID Connect login provider.
/// </summary>
public class OpenIdConnectProviderSettings
{
    /// <summary>
    /// Gets or sets the unique identifier. Existing accounts are linked to it, so it must not change.
    /// </summary>
    [Required]
    [RegularExpression("^[a-z0-9-]+$")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the name shown to users.
    /// </summary>
    [Required]
    public string DisplayName { get; set; } = null!;

    /// <summary>
    /// Gets or sets the issuer url.
    /// </summary>
    [Required]
    [Url]
    public string Authority { get; set; } = null!;

    /// <summary>
    /// Gets or sets the client id.
    /// </summary>
    [Required]
    public string ClientId { get; set; } = null!;

    /// <summary>
    /// Gets or sets the client secret.
    /// </summary>
    [Required]
    [JsonIgnore]
    public string ClientSecret { get; set; } = null!;
}
