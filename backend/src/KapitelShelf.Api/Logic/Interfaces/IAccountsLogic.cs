// <copyright file="IAccountsLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Claims;
using KapitelShelf.Api.DTOs.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace KapitelShelf.Api.Logic.Interfaces;

/// <summary>
/// The accounts logic interface.
/// </summary>
public interface IAccountsLogic
{
    /// <summary>
    /// Checks the password of an account and counts failed attempts towards its lockout.
    /// </summary>
    /// <param name="account">The account.</param>
    /// <param name="password">The password.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<SignInResult> CheckPasswordAsync(IdentityUser<Guid> account, string password);

    /// <summary>
    /// Prepares the administrator setup and its setup code.
    /// </summary>
    /// <param name="configuredCode">The configured setup code, or null to generate one.</param>
    /// <param name="dataDirectory">The directory to store a generated setup code in.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task InitializeSetupAsync(string? configuredCode, string dataDirectory);

    /// <summary>
    /// Checks whether the first administrator still has to be created.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<bool> IsSetupRequiredAsync();

    /// <summary>
    /// Creates the first administrator.
    /// </summary>
    /// <param name="username">The account name.</param>
    /// <param name="password">The account password.</param>
    /// <param name="code">The setup code.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> CreateAdminAsync(string username, string password, string code);

    /// <summary>
    /// Logs in with a local account.
    /// </summary>
    /// <param name="username">The account name.</param>
    /// <param name="password">The account password.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> LoginAsync(string username, string password);

    /// <summary>
    /// Retrieves the configured external login providers.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<List<ExternalProviderDTO>> GetExternalProvidersAsync();

    /// <summary>
    /// Creates the properties to start an external login.
    /// </summary>
    /// <param name="provider">The provider name.</param>
    /// <param name="callbackUrl">The url to open after the provider login.</param>
    /// <returns>The authentication properties.</returns>
    AuthenticationProperties ConfigureExternalLogin(string provider, string? callbackUrl);

    /// <summary>
    /// Completes an external login and creates the account on the first login.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> ExternalLoginAsync();

    /// <summary>
    /// Hands an external login over from the browser to the mobile app, which completes it.
    /// </summary>
    /// <param name="challenge">The SHA-256 hash of the verifier of the app, as hex string.</param>
    /// <returns>A one-time code for the app, or null if the external login failed.</returns>
    Task<string?> CreateAppLoginCodeAsync(string challenge);

    /// <summary>
    /// Completes an external login in the mobile app.
    /// </summary>
    /// <param name="code">The one-time code.</param>
    /// <param name="verifier">The verifier that belongs to the challenge.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> CompleteAppLoginAsync(string code, string verifier);

    /// <summary>
    /// Logs out the current account.
    /// </summary>
    /// <param name="returnUrl">The url to open after logging out of the external provider.</param>
    /// <returns>The url to log out of the external provider, or null for a local account.</returns>
    Task<string?> LogoutAsync(string returnUrl);

    /// <summary>
    /// Retrieves all accounts.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<List<AccountDTO>> GetAccountsAsync();

    /// <summary>
    /// Retrieves the account of the logged in user.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<AccountDTO?> GetCurrentAccountAsync(ClaimsPrincipal principal);

    /// <summary>
    /// Sets or removes the role of an account and invalidates its sessions.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="accountId">The id of the account to update.</param>
    /// <param name="role">The role, or null to remove it.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> SetRoleAsync(ClaimsPrincipal principal, Guid accountId, string? role);

    /// <summary>
    /// Creates a local account.
    /// </summary>
    /// <param name="username">The account name.</param>
    /// <param name="password">The account password.</param>
    /// <param name="role">The role.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> CreateAccountAsync(string username, string password, string role);

    /// <summary>
    /// Renames a local account and invalidates its sessions, except for the current one.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="accountId">The id of the account to update.</param>
    /// <param name="username">The new account name.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> UpdateAccountAsync(ClaimsPrincipal principal, Guid accountId, string username);

    /// <summary>
    /// Disables or enables an account. Disabling it invalidates its sessions.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="accountId">The id of the account to update.</param>
    /// <param name="disabled">Whether the account is disabled.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> SetDisabledAsync(ClaimsPrincipal principal, Guid accountId, bool disabled);

    /// <summary>
    /// Sets a new password for the local account of another user, unlocks it after too many failed logins and invalidates its sessions.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="accountId">The id of the account to update.</param>
    /// <param name="newPassword">The new password.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> ResetPasswordAsync(ClaimsPrincipal principal, Guid accountId, string newPassword);

    /// <summary>
    /// Deletes an account and invalidates its sessions.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="accountId">The id of the account to delete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> DeleteAccountAsync(ClaimsPrincipal principal, Guid accountId);

    /// <summary>
    /// Changes the password of the logged in user and invalidates all other sessions.
    /// </summary>
    /// <param name="principal">The logged in user.</param>
    /// <param name="currentPassword">The current password.</param>
    /// <param name="newPassword">The new password.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<IdentityResult> ChangePasswordAsync(ClaimsPrincipal principal, string currentPassword, string newPassword);
}
