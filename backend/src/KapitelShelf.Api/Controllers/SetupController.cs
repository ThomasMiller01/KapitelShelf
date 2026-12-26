// <copyright file="SetupController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.Logic.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers;

/// <summary>
/// One-time setup.
/// </summary>
/// <param name="accountsLogic">Accounts logic.</param>
[ApiController]
[Route("setup")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SetupController(IAccountsLogic accountsLogic) : ControllerBase
{
    private readonly IAccountsLogic accountsLogic = accountsLogic;

    /// <summary>
    /// Checks whether setup is required.
    /// </summary>
    /// <returns>True when a setup is required.</returns>
    [HttpGet]
    public async Task<ActionResult<bool>> Required() => await this.accountsLogic.IsSetupRequiredAsync();

    /// <summary>
    /// Setup first initialization.
    /// </summary>
    /// <param name="request">Setup information.</param>
    /// <returns>The setup result.</returns>
    [HttpPost]
    [RequestSizeLimit(16384)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Setup(SetupDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await this.accountsLogic.CreateAdminAsync(request.Username, request.Password, request.Code);
        if (result.Succeeded)
        {
            return NoContent();
        }

        if (result.Errors.Any(error => error.Code == "InvalidSetupCode"))
        {
            return StatusCode(StatusCodes.Status403Forbidden, result.Errors);
        }

        return result.Errors.Any(error => error.Code == "AccountsAlreadyExist")
            ? Conflict(result.Errors)
            : BadRequest(result.Errors);
    }
}
