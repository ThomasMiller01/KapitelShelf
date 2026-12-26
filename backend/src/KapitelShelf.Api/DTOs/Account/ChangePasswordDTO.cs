// <copyright file="ChangePasswordDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// A password change of the logged in user.
/// </summary>
public class ChangePasswordDTO
{
    /// <summary>
    /// Gets or sets the current password.
    /// </summary>
    [Required]
    [MaxLength(1024)]
    public string CurrentPassword { get; set; } = null!;

    /// <summary>
    /// Gets or sets the new password.
    /// </summary>
    [Required]
    [MaxLength(1024)]
    public string NewPassword { get; set; } = null!;
}
