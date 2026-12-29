// <copyright file="IAccessTokensLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Data.Models.AccessTokens;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// Interface for the access tokens logic.
/// </summary>
public interface IAccessTokensLogic
{
    /// <summary>
    /// Get the access tokens an account created for a user profile.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="userId">The user profile id.</param>
    /// <returns>The access tokens, newest first.</returns>
    Task<List<AccessTokenDTO>> GetAccessTokensAsync(Guid accountId, Guid userId);

    /// <summary>
    /// Create an access token for an account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="createDto">The new access token.</param>
    /// <returns>The created token, or null if the user profile does not exist.</returns>
    Task<CreatedAccessTokenDTO?> CreateAccessTokenAsync(Guid accountId, CreateAccessTokenDTO createDto);

    /// <summary>
    /// Revoke an access token of an account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="accessTokenId">The access token id.</param>
    /// <returns>False if the account has no such token, otherwise true.</returns>
    Task<bool> RevokeAccessTokenAsync(Guid accountId, Guid accessTokenId);

    /// <summary>
    /// Find the access token that belongs to a token, if its account may still log in.
    /// </summary>
    /// <param name="token">The token.</param>
    /// <returns>The access token, or null if the token is not valid.</returns>
    Task<AccessTokenModel?> ValidateAsync(string token);
}
