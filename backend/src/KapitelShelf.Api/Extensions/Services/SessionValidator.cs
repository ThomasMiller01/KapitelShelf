// <copyright file="SessionValidator.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KapitelShelf.Api.Extensions.Services;

/// <summary>
/// Rejects sessions of accounts that were disabled, deleted or changed since the login.
/// </summary>
/// <param name="options">The options.</param>
/// <param name="signInManager">The sign in manager.</param>
/// <param name="logger">The logger factory.</param>
public class SessionValidator(
    IOptions<SecurityStampValidatorOptions> options,
    SignInManager<IdentityUser<Guid>> signInManager,
    ILoggerFactory logger) : SecurityStampValidator<IdentityUser<Guid>>(options, signInManager, logger)
{
    /// <summary>
    /// Keep the valid session as it is. The default issues a new cookie, which could undo a logout when it is
    /// sent with every response. The cookie is still current, because every account change invalidates it.
    /// </summary>
    /// <param name="user">The account.</param>
    /// <param name="context">The context.</param>
    /// <returns>A completed task.</returns>
    protected override Task SecurityStampVerified(IdentityUser<Guid> user, CookieValidatePrincipalContext context) => Task.CompletedTask;
}
