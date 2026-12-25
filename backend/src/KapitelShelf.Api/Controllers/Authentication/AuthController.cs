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

    // a local installation runs the frontend on its default port, otherwise it shares the host with the api
    private readonly string? frontendUrl = !string.IsNullOrEmpty(settings.FrontendDomain)
        ? settings.FrontendDomain
        : new Uri(settings.Domain).IsLoopback ? "http://localhost:5173" : null;

    /// <summary>
    /// Log in with a local account.
    /// </summary>
    /// <param name="request">The credentials.</param>
    /// <returns>The login result.</returns>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await this.accountsLogic.LoginAsync(request.Username, request.Password);

        return result.Succeeded ? NoContent() : this.LoginError(result);
    }

    /// <summary>
    /// List the external login providers.
    /// </summary>
    /// <returns>The providers.</returns>
    [HttpGet("providers")]
    public async Task<ActionResult<List<ExternalProviderDTO>>> GetProviders() => await this.accountsLogic.GetExternalProvidersAsync();

    /// <summary>
    /// Start an external login. Open this in the browser, it redirects to the provider.
    /// </summary>
    /// <param name="name">The provider name.</param>
    /// <param name="returnUrl">The local or frontend url to open after the login. Defaults to the frontend.</param>
    /// <returns>A redirect to the provider.</returns>
    [HttpGet("providers/{name}/login")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExternalLogin(string name, string? returnUrl = null)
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

        var callbackUrl = Url.Action(nameof(this.ExternalLoginCallback), new { returnUrl });
        return Challenge(this.accountsLogic.ConfigureExternalLogin(name, callbackUrl), name);
    }

    /// <summary>
    /// Complete an external login.
    /// </summary>
    /// <param name="returnUrl">The local or frontend url to open after the login. Defaults to the frontend.</param>
    /// <returns>A redirect to the return url.</returns>
    [HttpGet("external-callback")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null)
    {
        returnUrl ??= this.frontendUrl ?? "/";
        if (!this.IsAllowedReturnUrl(returnUrl))
        {
            return BadRequest();
        }

        var result = await this.accountsLogic.ExternalLoginAsync();
        return result.Succeeded ? Redirect(returnUrl) : this.LoginError(result);
    }

    /// <summary>
    /// Log out.
    /// </summary>
    /// <returns>A task.</returns>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await this.accountsLogic.LogoutAsync();
        return NoContent();
    }

    /// <summary>
    /// Get the current account.
    /// </summary>
    /// <returns>The account.</returns>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AccountDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AccountDTO>> GetCurrentAccount()
    {
        var account = await this.accountsLogic.GetCurrentAccountAsync(User);
        return account is null ? Unauthorized() : account;
    }

    private bool IsAllowedReturnUrl(string returnUrl) => Url.IsLocalUrl(returnUrl)
        || (this.frontendUrl is not null
            && Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri)
            && uri.GetLeftPart(UriPartial.Authority) == new Uri(this.frontendUrl).GetLeftPart(UriPartial.Authority));

    private ObjectResult LoginError(IdentityResult result) => StatusCode(
        result.Errors.First().Code switch
        {
            "InvalidCredentials" => StatusCodes.Status401Unauthorized,
            "ApprovalPending" => StatusCodes.Status403Forbidden,
            "SetupRequired" or nameof(IdentityErrorDescriber.DuplicateUserName) => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        },
        result.Errors);
}
