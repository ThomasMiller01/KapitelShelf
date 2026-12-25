// <copyright file="UpdateAccountDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// The editable details of an account.
/// </summary>
public class UpdateAccountDTO
{
    /// <summary>
    /// Gets or sets the account name.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Username { get; set; } = null!;
}
