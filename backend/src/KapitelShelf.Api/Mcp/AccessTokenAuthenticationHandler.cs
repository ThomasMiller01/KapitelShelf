// <copyright file="AccessTokenAuthenticationHandler.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data.Models.AccessTokens;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// Authenticates MCP clients with an access token.
/// </summary>
/// <param name="options">The options.</param>
/// <param name="logger">The logger factory.</param>
/// <param name="encoder">The url encoder.</param>
/// <param name="accessTokensLogic">The access tokens logic.</param>
public class AccessTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAccessTokensLogic accessTokensLogic) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <summary>
    /// The name of the authentication scheme.
    /// </summary>
    public const string SchemeName = "AccessToken";

    /// <summary>
    /// The claim with the id of the user profile the token acts as.
    /// </summary>
    public const string ProfileClaim = "kapitelshelf:profile";

    /// <summary>
    /// The claim with the id of the token.
    /// </summary>
    public const string TokenClaim = "kapitelshelf:token";

    /// <summary>
    /// The claim with the scope of the token.
    /// </summary>
    public const string ScopeClaim = "kapitelshelf:scope";

    private const string Bearer = "Bearer";

    private readonly IAccessTokensLogic accessTokensLogic = accessTokensLogic;

    /// <summary>
    /// Check whether a client can change data.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <returns>True if its token has read and write access.</returns>
    public static bool CanWrite(ClaimsPrincipal? user) => user?.HasClaim(ScopeClaim, nameof(AccessTokenScope.ReadWrite)) == true;

    /// <inheritdoc/>
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!AuthenticationHeaderValue.TryParse(this.Request.Headers.Authorization, out var header)
            || !string.Equals(header.Scheme, Bearer, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        var accessToken = await this.accessTokensLogic.ValidateAsync(header.Parameter);
        if (accessToken is null)
        {
            return AuthenticateResult.Fail("The access token is not valid.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, accessToken.AccountId.ToString()),
                new Claim(TokenClaim, accessToken.Id.ToString()),
                new Claim(ProfileClaim, accessToken.UserId.ToString()),
                new Claim(ScopeClaim, accessToken.Scope.ToString()),
            ],
            this.Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), this.Scheme.Name));
    }

    /// <inheritdoc/>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // tell clients whether the token is missing or not valid
        var result = await this.HandleAuthenticateOnceSafeAsync();
        await base.HandleChallengeAsync(properties);
        this.Response.Headers.WWWAuthenticate = result.Failure is null ? Bearer : $"{Bearer} error=\"invalid_token\"";
    }
}
