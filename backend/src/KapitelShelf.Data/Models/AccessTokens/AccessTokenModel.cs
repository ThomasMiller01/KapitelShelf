// <copyright file="AccessTokenModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.User;
using Microsoft.AspNetCore.Identity;

namespace KapitelShelf.Data.Models.AccessTokens;

/// <summary>
/// The access token model.
/// </summary>
public class AccessTokenModel
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the hash of the token. The token itself is not stored.
    /// </summary>
    public byte[] TokenHash { get; set; } = null!;

    /// <summary>
    /// Gets or sets the granted access.
    /// </summary>
    public AccessTokenScope Scope { get; set; }

    /// <summary>
    /// Gets or sets the id of the account this token belongs to.
    /// </summary>
    public Guid AccountId { get; set; }

    /// <summary>
    /// Gets or sets the account this token belongs to.
    /// </summary>
    public virtual IdentityUser<Guid> Account { get; set; } = null!;

    /// <summary>
    /// Gets or sets the id of the user profile this token acts as.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the user profile this token acts as.
    /// </summary>
    public virtual UserModel User { get; set; } = null!;

    /// <summary>
    /// Gets or sets the creation time.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
