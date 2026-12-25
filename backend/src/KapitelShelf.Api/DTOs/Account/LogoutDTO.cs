// <copyright file="LogoutDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// The result of a logout.
/// </summary>
public class LogoutDTO
{
    /// <summary>
    /// Gets or sets the url to open in the browser to also log out of the external provider, or null if that is not needed.
    /// </summary>
    public string? RedirectUrl { get; set; }
}
