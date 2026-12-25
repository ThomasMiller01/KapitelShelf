// <copyright file="ResetPasswordDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// A new password set by an administrator.
/// </summary>
public class ResetPasswordDTO
{
    /// <summary>
    /// Gets or sets the new password.
    /// </summary>
    [Required]
    [MaxLength(1024)]
    public string NewPassword { get; set; } = null!;
}
