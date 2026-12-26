// <copyright file="ExternalProviderDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// An external login provider.
/// </summary>
public class ExternalProviderDTO
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the name shown to users.
    /// </summary>
    public string DisplayName { get; set; } = null!;
}
