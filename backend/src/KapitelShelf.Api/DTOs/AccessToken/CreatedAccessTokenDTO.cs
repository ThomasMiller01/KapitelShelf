// <copyright file="CreatedAccessTokenDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.AccessToken;

/// <summary>
/// A created access token.
/// </summary>
public class CreatedAccessTokenDTO
{
    /// <summary>
    /// Gets or sets the token. It cannot be retrieved again.
    /// </summary>
    public string Token { get; set; } = null!;
}
