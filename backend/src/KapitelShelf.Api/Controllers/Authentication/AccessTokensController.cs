// <copyright file="AccessTokensController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Claims;
using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Api.Logic.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers.Authentication;

/// <summary>
/// Access tokens of the current account, used to connect to the MCP server.
/// </summary>
/// <param name="accessTokensLogic">The access tokens logic.</param>
[ApiController]
[Route("access-tokens")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class AccessTokensController(IAccessTokensLogic accessTokensLogic) : ControllerBase
{
    private readonly IAccessTokensLogic accessTokensLogic = accessTokensLogic;

    private Guid AccountId => Guid.Parse(this.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// List the access tokens the current account created for a user profile.
    /// </summary>
    /// <param name="userId">The user profile id.</param>
    /// <returns>The access tokens.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<AccessTokenDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AccessTokenDTO>>> GetAccessTokens([FromQuery] Guid userId) =>
        await this.accessTokensLogic.GetAccessTokensAsync(this.AccountId, userId);

    /// <summary>
    /// Create an access token for the current account. The token is only returned once.
    /// </summary>
    /// <param name="request">The new access token.</param>
    /// <returns>The created token.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(CreatedAccessTokenDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedAccessTokenDTO>> CreateAccessToken(CreateAccessTokenDTO request)
    {
        var token = await this.accessTokensLogic.CreateAccessTokenAsync(this.AccountId, request);
        return token is null ? NotFound() : token;
    }

    /// <summary>
    /// Revoke an access token of the current account.
    /// </summary>
    /// <param name="accessTokenId">The access token id.</param>
    /// <returns>The result.</returns>
    [HttpDelete("{accessTokenId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeAccessToken(Guid accessTokenId) =>
        await this.accessTokensLogic.RevokeAccessTokenAsync(this.AccountId, accessTokenId) ? NoContent() : NotFound();
}
