// <copyright file="SetupDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs;

/// <summary>
/// Credentials for initial administrator setup.
/// </summary>
public class SetupDTO
{
    /// <summary>
    /// Gets or sets the deployment setup code.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Code { get; set; } = null!;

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
