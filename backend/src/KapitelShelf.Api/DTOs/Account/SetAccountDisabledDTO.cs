// <copyright file="SetAccountDisabledDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// Whether an account is disabled.
/// </summary>
public class SetAccountDisabledDTO
{
    /// <summary>
    /// Gets or sets a value indicating whether the account is disabled.
    /// </summary>
    [Required]
    public bool? Disabled { get; set; }
}
