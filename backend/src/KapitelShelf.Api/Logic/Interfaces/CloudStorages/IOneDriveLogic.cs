// <copyright file="IOneDriveLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.CloudStorage;

namespace KapitelShelf.Api.Logic.Interfaces.CloudStorages;

/// <summary>
/// The onedrive logic interface.
/// </summary>
public interface IOneDriveLogic
{
    /// <summary>
    /// Get the url for the OAuth flow of OneDrive.
    /// </summary>
    /// <param name="redirectUrl">The url to redirect to after the OAuth flow finished.</param>
    /// <param name="userId">The profile that adds the storage. Its library receives the books of a new storage.</param>
    /// <returns>The OAuth url.</returns>
    Task<string> GetOAuthUrl(string redirectUrl, Guid? userId = null);

    /// <summary>
    /// Gets the OAuth token from the OAuth code.
    /// </summary>
    /// <param name="code">The OAuth code.</param>
    /// <returns>The OAuth tokens.</returns>
    Task<OAuthTokensDTO> GetOAuthTokensFromCode(string code);

    /// <summary>
    /// Generate the rclone config.
    /// </summary>
    /// <param name="tokens">The OAuth tokens.</param>
    /// <param name="userId">The profile that adds the storage. Its library receives the books of a new storage.</param>
    /// <returns>A task.</returns>
    Task GenerateRCloneConfig(OAuthTokensDTO tokens, Guid? userId = null);
}
