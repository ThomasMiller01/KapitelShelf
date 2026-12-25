// <copyright file="AccountsController.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KapitelShelf.Api.Controllers.Authentication;

/// <summary>
/// Account management for administrators.
/// </summary>
/// <param name="accountsLogic">Accounts logic.</param>
[ApiController]
[Route("accounts")]
[Authorize(Roles = AccountRoles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class AccountsController(IAccountsLogic accountsLogic) : ControllerBase
{
    private readonly IAccountsLogic accountsLogic = accountsLogic;

    /// <summary>
    /// List all accounts.
    /// </summary>
    /// <returns>The accounts.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<AccountDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AccountDTO>>> GetAccounts() => await this.accountsLogic.GetAccountsAsync();

    /// <summary>
    /// Set or remove the role of an account. Assigning a role approves the account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">The role.</param>
    /// <returns>The result.</returns>
    [HttpPut("{accountId}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetRole(Guid accountId, SetAccountRoleDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await this.accountsLogic.SetRoleAsync(User, accountId, request.Role);
        if (result.Succeeded)
        {
            return NoContent();
        }

        return result.Errors.Any(error => error.Code == "AccountNotFound")
            ? NotFound(result.Errors)
            : BadRequest(result.Errors);
    }
}
