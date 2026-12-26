// <copyright file="AuthController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers.Authentication;

/// <summary>
/// Local and external login.
/// </summary>
/// <param name="accountsLogic">Accounts logic.</param>
/// <param name="settings">The settings.</param>
[ApiController]
[Route("auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(IAccountsLogic accountsLogic, KapitelShelfSettings settings) : ControllerBase
{
    private readonly IAccountsLogic accountsLogic = accountsLogic;

    private readonly MobileSettings mobileSettings = settings.Mobile;

    private readonly string? frontendUrl = settings.GetFrontendUrl();

    private string LoginPageUrl => $"{this.frontendUrl?.TrimEnd('/')}/login";

    /// <summary>
    /// Log in with a local account.
    /// </summary>
    /// <param name="request">The credentials.</param>
    /// <returns>The login result.</returns>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await this.accountsLogic.LoginAsync(request.Username, request.Password);

        if (result.Succeeded)
        {
            return NoContent();
        }

        return result.Errors.Any(error => error.Code == "ApprovalPending")
            ? StatusCode(StatusCodes.Status403Forbidden, result.Errors)
            : Unauthorized(result.Errors);
    }

    /// <summary>
    /// List the external login providers.
    /// </summary>
    /// <returns>The providers.</returns>
    [HttpGet("providers")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ExternalProviderDTO>>> GetProviders() => await this.accountsLogic.GetExternalProvidersAsync();

    /// <summary>
    /// Start an external login. Open this in the browser, it redirects to the provider.
    /// </summary>
    /// <param name="name">The provider name.</param>
    /// <param name="returnUrl">The local or frontend url to open after the login. Defaults to the frontend.</param>
    /// <param name="appChallenge">The SHA-256 hash of a secret of the mobile app. Returns to the app with a one-time code instead of logging in the browser.</param>
    /// <returns>A redirect to the provider.</returns>
    [HttpGet("providers/{name}/login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExternalLogin(string name, string? returnUrl = null, string? appChallenge = null)
    {
        returnUrl ??= this.frontendUrl ?? "/";
        var externalProviders = await this.accountsLogic.GetExternalProvidersAsync();
        if (!externalProviders.Any(x => x.Name == name))
        {
            return NotFound();
        }

        if (!this.IsAllowedReturnUrl(returnUrl))
        {
            return BadRequest();
        }

        var callbackUrl = Url.Action(nameof(this.ExternalLoginCallback), new { returnUrl, appChallenge });
        return Challenge(this.accountsLogic.ConfigureExternalLogin(name, callbackUrl), name);
    }

    /// <summary>
    /// Complete an external login.
    /// </summary>
    /// <param name="returnUrl">The local or frontend url to open after the login. Defaults to the frontend.</param>
    /// <param name="appChallenge">The challenge of the mobile app, if it started the login.</param>
    /// <returns>A redirect to the return url, or to the login page of the frontend with an error code if the login failed.</returns>
    [HttpGet("external-callback")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? appChallenge = null)
    {
        if (appChallenge is not null)
        {
            var code = await this.accountsLogic.CreateAppLoginCodeAsync(appChallenge);
            return Redirect(code is null
                ? $"{this.mobileSettings.AppUrl}?error=ExternalLoginFailed"
                : $"{this.mobileSettings.AppUrl}?code={code}");
        }

        returnUrl ??= this.frontendUrl ?? "/";
        if (!this.IsAllowedReturnUrl(returnUrl))
        {
            return BadRequest();
        }

        var result = await this.accountsLogic.ExternalLoginAsync();
        if (result.Succeeded)
        {
            return Redirect(returnUrl);
        }

        // the browser opened this page directly, so let the frontend explain the error
        var error = Uri.EscapeDataString(result.Errors.First().Code);
        return Redirect($"{this.LoginPageUrl}?error={error}");
    }

    /// <summary>
    /// Complete an external login in the mobile app.
    /// </summary>
    /// <param name="request">The one-time code and the secret of the app.</param>
    /// <returns>The login result.</returns>
    [HttpPost("app-login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CompleteAppLogin(CompleteAppLoginDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await this.accountsLogic.CompleteAppLoginAsync(request.Code, request.Verifier);
        return result.Succeeded ? NoContent() : Unauthorized(result.Errors);
    }

    /// <summary>
    /// Log out. For an external account, open the returned url in the browser to also log out of the provider.
    /// </summary>
    /// <returns>The logout result.</returns>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LogoutDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LogoutDTO>> Logout()
    {
        var returnUrl = Request.Headers.Origin == this.mobileSettings.AppOrigin ? this.mobileSettings.AppUrl : this.LoginPageUrl;
        return new LogoutDTO { RedirectUrl = await this.accountsLogic.LogoutAsync(returnUrl) };
    }

    /// <summary>
    /// Get the current account.
    /// </summary>
    /// <returns>The account.</returns>
    [HttpGet("me")]
    [ProducesResponseType(typeof(AccountDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountDTO>> GetCurrentAccount()
    {
        var account = await this.accountsLogic.GetCurrentAccountAsync(User);
        return account is null ? Unauthorized() : account;
    }

    /// <summary>
    /// Change the password of the current account. All other sessions of the account are logged out.
    /// </summary>
    /// <param name="request">The current and new password.</param>
    /// <returns>The result.</returns>
    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await this.accountsLogic.ChangePasswordAsync(User, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors);
    }

    private bool IsAllowedReturnUrl(string returnUrl) => Url.IsLocalUrl(returnUrl)
        || (this.frontendUrl is not null
            && Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri)
            && uri.GetLeftPart(UriPartial.Authority) == new Uri(this.frontendUrl).GetLeftPart(UriPartial.Authority));
}
