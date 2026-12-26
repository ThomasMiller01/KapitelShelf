// <copyright file="LoginDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// Credentials for a local login.
/// </summary>
public class LoginDTO
{
    /// <summary>
    /// Gets or sets the account name.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Username { get; set; } = null!;

    /// <summary>
    /// Gets or sets the account password.
    /// </summary>
    [Required]
    [MaxLength(1024)]
    public string Password { get; set; } = null!;
}
