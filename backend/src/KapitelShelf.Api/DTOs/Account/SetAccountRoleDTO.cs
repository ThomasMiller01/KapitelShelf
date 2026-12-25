// <copyright file="SetAccountRoleDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;
using KapitelShelf.Data.Resources;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// The role to assign to an account.
/// </summary>
public class SetAccountRoleDTO
{
    /// <summary>
    /// Gets or sets the role (Admin or User), or null to remove access.
    /// </summary>
    [AllowedValues(AccountRoles.Admin, AccountRoles.User, null)]
    public string? Role { get; set; }
}
