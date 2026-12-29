// <copyright file="AccessTokenScope.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models.AccessTokens;

/// <summary>
/// The access that an access token grants.
/// </summary>
public enum AccessTokenScope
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
