// <copyright file="AccountsLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Transactions;
using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.Internal;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="AccountsLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="userManager">The user manager.</param>
/// <param name="signInManager">The sign in manager.</param>
public class AccountsLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager) : IAccountsLogic
{
    private const string ExternalProviderKey = "ExternalProvider";

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly UserManager<IdentityUser<Guid>> userManager = userManager;

    private readonly SignInManager<IdentityUser<Guid>> signInManager = signInManager;

    /// <inheritdoc/>
    public Task<SignInResult> CheckPasswordAsync(IdentityUser<Guid> account, string password) => this.signInManager.CheckPasswordSignInAsync(account, password, lockoutOnFailure: true);

    /// <inheritdoc/>
    public async Task InitializeSetupAsync(string? configuredCode, string dataDirectory)
    {
        using var transaction = CreateTransaction();
        await using var context = await this.dbContextFactory.CreateDbContextAsync();
        var openSetup = context.Set<AdminSetupModel>().Where(x => !x.Completed);

        if (await context.Users.AnyAsync())
        {
            // user already created, setup is complete
            await CompleteSetupAsync(openSetup);
        }
        else if (!string.IsNullOrEmpty(configuredCode))
        {
            // use setup code configured in appsettings or via environment variable
            if (configuredCode.Length is < 32 or > 256 || configuredCode.Trim() != configuredCode)
            {
                throw new InvalidOperationException("'KapitelShelf.SetupCode' must contain 32 to 256 characters.");
            }

            var hash = Digest(configuredCode);
            await openSetup.ExecuteUpdateAsync(x => x.SetProperty(y => y.CodeHash, hash));
        }
        else
        {
            // create random setup code, unless there already is one, and store as file in data dir
            var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
            var hash = Digest(code);
            if (await openSetup.Where(x => x.CodeHash == null).ExecuteUpdateAsync(x => x.SetProperty(y => y.CodeHash, hash)) == 1)
            {
                await WriteSetupCodeAsync(dataDirectory, code);
            }
        }

        transaction.Complete();
    }

    /// <inheritdoc/>
    public async Task<bool> IsSetupRequiredAsync()
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.Set<AdminSetupModel>().AnyAsync(x => !x.Completed && x.CodeHash != null)
            && !await context.Users.AnyAsync();
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> CreateAdminAsync(string username, string password, string code)
    {
        using var transaction = CreateTransaction();
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        // only one request can complete the setup, it is reopened by the transaction if creating the account fails
        var hash = Digest(code);
        if (await CompleteSetupAsync(context.Set<AdminSetupModel>().Where(x => !x.Completed && x.CodeHash == hash)) == 0)
        {
            return await this.IsSetupRequiredAsync()
                ? Failed("InvalidSetupCode", "The setup code is invalid.")
                : Failed("AccountsAlreadyExist", "Administrator setup has already been completed.");
        }

        var account = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = username,
        };
        var result = await this.userManager.CreateAsync(account, password);
        if (result.Succeeded)
        {
            result = await this.userManager.AddToRoleAsync(account, AccountRoles.Admin);
        }

        if (result.Succeeded)
        {
            transaction.Complete();
        }

        return result;
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> LoginAsync(string username, string password)
    {
        var account = await this.userManager.FindByNameAsync(username);
        if (account is null || !(await this.CheckPasswordAsync(account, password)).Succeeded)
        {
            return Failed("InvalidCredentials", "The username or password is invalid, or the account is temporarily locked.");
        }

        if (!await this.IsApprovedAsync(account))
        {
            return ApprovalPending();
        }

        await this.signInManager.SignInAsync(account, isPersistent: false);
        return IdentityResult.Success;
    }

    /// <inheritdoc/>
    public async Task<List<ExternalProviderDTO>> GetExternalProvidersAsync() =>
        (await this.signInManager.GetExternalAuthenticationSchemesAsync())
            .Select(x => new ExternalProviderDTO { Name = x.Name, DisplayName = x.DisplayName! })
            .ToList();

    /// <inheritdoc/>
    public AuthenticationProperties ConfigureExternalLogin(string provider, string? callbackUrl) =>
        this.signInManager.ConfigureExternalAuthenticationProperties(provider, callbackUrl);

    /// <inheritdoc/>
    public async Task<IdentityResult> ExternalLoginAsync()
    {
        var login = await this.signInManager.GetExternalLoginInfoAsync();
        if (login is null)
        {
            return Failed("ExternalLoginFailed", "The external login was cancelled or has expired.");
        }

        // the external cookie is only needed once
        await this.signInManager.Context.SignOutAsync(IdentityConstants.ExternalScheme);

        if (await this.IsSetupRequiredAsync())
        {
            return Failed("SetupRequired", "The first administrator must be created before using an external login.");
        }

        var account = await this.userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey);
        if (account is null)
        {
            var result = await this.CreateExternalAccountAsync(login);
            return result.Succeeded ? ApprovalPending() : result;
        }

        if (!await this.IsApprovedAsync(account))
        {
            return ApprovalPending();
        }

        if (!await this.signInManager.CanSignInAsync(account) || await this.userManager.IsLockedOutAsync(account))
        {
            return Failed("ExternalLoginFailed", "The account is not allowed to log in.");
        }

        // remember the provider and its id token, both are needed to log out of the provider
        var properties = new AuthenticationProperties();
        properties.SetString(ExternalProviderKey, login.LoginProvider);
        properties.StoreTokens(login.AuthenticationTokens ?? []);
        await this.signInManager.SignInAsync(account, properties, login.LoginProvider);
        return IdentityResult.Success;
    }

    /// <inheritdoc/>
    public async Task<string?> LogoutAsync(string returnUrl)
    {
        var context = this.signInManager.Context;
        var session = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        await this.signInManager.SignOutAsync();

        var provider = session.Properties?.GetString(ExternalProviderKey);
        if (provider is null)
        {
            return null;
        }

        try
        {
            await context.SignOutAsync(provider, new AuthenticationProperties { RedirectUri = returnUrl });
        }
        catch (InvalidOperationException)
        {
            // the provider was removed, is not reachable or does not support a logout, the local logout is still done
            return null;
        }

        // the frontend has to open the url itself, because it cannot follow a redirect to the provider
        var redirectUrl = context.Response.Headers.Location.ToString();
        context.Response.Headers.Location = default;
        context.Response.StatusCode = StatusCodes.Status200OK;
        return redirectUrl;
    }

    /// <inheritdoc/>
    public async Task<List<AccountDTO>> GetAccountsAsync()
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await QueryAccounts(context).ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<AccountDTO?> GetCurrentAccountAsync(ClaimsPrincipal principal)
    {
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        var id = Guid.Parse(this.userManager.GetUserId(principal)!);
        return await QueryAccounts(context).SingleOrDefaultAsync(x => x.Id == id);
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> SetRoleAsync(ClaimsPrincipal principal, Guid accountId, string? role)
    {
        if (this.userManager.GetUserId(principal) == accountId.ToString())
        {
            return Failed("CannotChangeOwnRole", "You cannot change your own role.");
        }

        var account = await this.userManager.FindByIdAsync(accountId.ToString());
        if (account is null)
        {
            return Failed("AccountNotFound", "The account does not exist.");
        }

        var result = await this.userManager.RemoveFromRolesAsync(account, await this.userManager.GetRolesAsync(account));
        if (result.Succeeded && role is not null)
        {
            result = await this.userManager.AddToRoleAsync(account, role);
        }

        // changing the security stamp invalidates existing sessions
        return result.Succeeded ? await this.userManager.UpdateSecurityStampAsync(account) : result;
    }

    private static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static IdentityResult ApprovalPending() =>
        Failed("ApprovalPending", "An administrator must approve this account before it can be used.");

    private static byte[] Digest(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));

    private static IQueryable<AccountDTO> QueryAccounts(KapitelShelfDBContext context) => context.Users
        .OrderBy(x => x.UserName)
        .Select(x => new AccountDTO
        {
            Id = x.Id,
            Username = x.UserName!,
            Role = context.UserRoles
                .Where(y => y.UserId == x.Id)
                .Join(context.Roles, y => y.RoleId, y => y.Id, (_, y) => y.Name)
                .FirstOrDefault(),
            Provider = context.UserLogins
                .Where(y => y.UserId == x.Id)
                .Select(y => y.LoginProvider)
                .FirstOrDefault(),
        });

    private static Task<int> CompleteSetupAsync(IQueryable<AdminSetupModel> setup) => setup
        .ExecuteUpdateAsync(x => x.SetProperty(y => y.Completed, true).SetProperty(y => y.CodeHash, (byte[]?)null));

    private static async Task WriteSetupCodeAsync(string dataDirectory, string code)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        // replace a stale file left by a previous database or interrupted initialization
        Directory.CreateDirectory(dataDirectory);
        var path = Path.Combine(dataDirectory, "admin-setup-code.txt");
        File.Delete(path);
        await using var file = new FileStream(path, options);
        await file.WriteAsync(Encoding.UTF8.GetBytes(code));
    }

    /// <summary>
    /// Create a transaction that also covers the separate dbContext of the user manager.
    /// </summary>
    /// <returns>The transaction.</returns>
    private static TransactionScope CreateTransaction() => new(
        TransactionScopeOption.Required,
        new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
        TransactionScopeAsyncFlowOption.Enabled);

    private async Task<bool> IsApprovedAsync(IdentityUser<Guid> account) => (await this.userManager.GetRolesAsync(account)).Count > 0;

    private async Task<IdentityResult> CreateExternalAccountAsync(ExternalLoginInfo login)
    {
        var account = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = login.Principal.FindFirstValue("preferred_username") ?? login.Principal.FindFirstValue(ClaimTypes.Email),
        };

        using var transaction = CreateTransaction();
        var result = await this.userManager.CreateAsync(account);
        if (result.Succeeded)
        {
            result = await this.userManager.AddLoginAsync(account, login);
        }

        if (result.Succeeded)
        {
            transaction.Complete();
        }

        return result;
    }
}
