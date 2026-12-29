// <copyright file="AccessTokenScopeDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.AccessToken;

/// <summary>
/// The access that an access token grants.
/// </summary>
public enum AccessTokenScopeDTO
{
    /// <summary>
    /// Only read data.
    /// </summary>
    ReadOnly,

    /// <summary>
    /// Read and change data.
    /// </summary>
    ReadWrite,
}
