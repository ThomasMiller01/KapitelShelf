// <copyright file="CreateAccountDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Data.Resources;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// A new local account.
/// </summary>
public class CreateAccountDTO
{
    /// <summary>
    /// Gets or sets the account name.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Username { get; set; } = null!;

    /// <summary>
    /// Gets or sets the initial password.
    /// </summary>
    [Required]
    [MaxLength(1024)]
    public string Password { get; set; } = null!;

    /// <summary>
    /// Gets or sets the role (Admin or User).
    /// </summary>
    [Required]
    [AllowedValues(AccountRoles.Admin, AccountRoles.User)]
    public string Role { get; set; } = null!;
}
