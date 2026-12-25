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
        return this.ToActionResult(await this.accountsLogic.SetRoleAsync(User, accountId, request.Role));
    }

    /// <summary>
    /// Create a local account.
    /// </summary>
    /// <param name="request">The account.</param>
    /// <returns>The result.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccount(CreateAccountDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.ToActionResult(await this.accountsLogic.CreateAccountAsync(request.Username, request.Password, request.Role));
    }

    /// <summary>
    /// Edit the details of a local account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">The new details.</param>
    /// <returns>The result.</returns>
    [HttpPut("{accountId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAccount(Guid accountId, UpdateAccountDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.ToActionResult(await this.accountsLogic.UpdateAccountAsync(User, accountId, request.Username));
    }

    /// <summary>
    /// Disable or enable an account. A disabled account cannot log in and is logged out everywhere.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">Whether the account is disabled.</param>
    /// <returns>The result.</returns>
    [HttpPut("{accountId}/disabled")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetDisabled(Guid accountId, SetAccountDisabledDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.ToActionResult(await this.accountsLogic.SetDisabledAsync(User, accountId, request.Disabled!.Value));
    }

    /// <summary>
    /// Reset the password of a local account of another user.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="request">The new password.</param>
    /// <returns>The result.</returns>
    [HttpPut("{accountId}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(Guid accountId, ResetPasswordDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return this.ToActionResult(await this.accountsLogic.ResetPasswordAsync(User, accountId, request.NewPassword));
    }

    /// <summary>
    /// Delete an account.
    /// </summary>
    /// <param name="accountId">The account id.</param>
    /// <returns>The result.</returns>
    [HttpDelete("{accountId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(IEnumerable<IdentityError>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAccount(Guid accountId) =>
        this.ToActionResult(await this.accountsLogic.DeleteAccountAsync(User, accountId));

    private IActionResult ToActionResult(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return NoContent();
        }

        return result.Errors.Any(error => error.Code == "AccountNotFound")
            ? NotFound(result.Errors)
            : BadRequest(result.Errors);
    }
}
