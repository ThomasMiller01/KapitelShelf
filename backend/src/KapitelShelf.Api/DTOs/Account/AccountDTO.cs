// <copyright file="AccountDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// A login account.
/// </summary>
public class AccountDTO
{
    /// <summary>
    /// Gets or sets the account id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the account name.
    /// </summary>
    public string Username { get; set; } = null!;

    /// <summary>
    /// Gets or sets the role, or null when the account is waiting for approval.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// Gets or sets the external provider the account came from, or null for a local account.
    /// </summary>
    public string? Provider { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an administrator disabled the account.
    /// </summary>
    public bool IsDisabled { get; set; }
}
