// <copyright file="CreateAccessTokenDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.AccessToken;

/// <summary>
/// A new access token.
/// </summary>
public class CreateAccessTokenDTO
{
    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the granted access.
    /// </summary>
    [EnumDataType(typeof(AccessTokenScopeDTO))]
    public AccessTokenScopeDTO Scope { get; set; }

    /// <summary>
    /// Gets or sets the id of the user profile this token acts as.
    /// </summary>
    public Guid UserId { get; set; }
}
