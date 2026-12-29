// <copyright file="AccountsLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Transactions;
using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.Internal;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initializes a new instance of the <see cref="AccountsLogic"/> class.
/// </summary>
/// <param name="dbContextFactory">The dbContext factory.</param>
/// <param name="userManager">The user manager.</param>
/// <param name="signInManager">The sign in manager.</param>
/// <param name="notifications">The notifications logic.</param>
/// <param name="cache">The memory cache.</param>
public class AccountsLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager,
    INotificationsLogic notifications,
    IMemoryCache cache) : IAccountsLogic
{
    // a disabled account is locked forever, unlike the temporary lockout after too many failed logins
    internal static readonly DateTimeOffset DisabledLockoutEnd = DateTimeOffset.MaxValue;

    private const string ExternalProviderKey = "ExternalProvider";

    private static readonly TimeSpan AppLoginLifetime = TimeSpan.FromMinutes(2);

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly UserManager<IdentityUser<Guid>> userManager = userManager;

    private readonly SignInManager<IdentityUser<Guid>> signInManager = signInManager;

    private readonly INotificationsLogic notifications = notifications;

    private readonly IMemoryCache cache = cache;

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

        var result = await this.CreateLocalAccountAsync(username, password, AccountRoles.Admin);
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
            return Failed("InvalidCredentials", "The username or password is invalid, or the account is locked or disabled.");
        }

        if (!await this.IsApprovedAsync(account))
        {
            return ApprovalPending();
        }

        await this.signInManager.SignInAsync(account, isPersistent: true);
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
        var login = await this.TakeExternalLoginAsync();
        return login is null ? ExternalLoginExpired() : await this.ExternalLoginAsync(login);
    }

    /// <inheritdoc/>
    public async Task<string?> CreateAppLoginCodeAsync(string challenge)
    {
        var login = await this.TakeExternalLoginAsync();
        if (login is null)
        {
            return null;
        }

        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        this.cache.Set(AppLoginKey(code), (login, challenge), AppLoginLifetime);
        return code;
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> CompleteAppLoginAsync(string code, string verifier)
    {
        if (!this.cache.TryGetValue<(ExternalLoginInfo Login, string Challenge)>(AppLoginKey(code), out var appLogin))
        {
            return ExternalLoginExpired();
        }

        this.cache.Remove(AppLoginKey(code));

        // another app can intercept the code, but does not know the verifier
        return string.Equals(Convert.ToHexString(Digest(verifier)), appLogin.Challenge, StringComparison.OrdinalIgnoreCase)
            ? await this.ExternalLoginAsync(appLogin.Login)
            : ExternalLoginExpired();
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
        if (this.IsOwnAccount(principal, accountId))
        {
            return Failed("CannotChangeOwnRole", "You cannot change your own role.");
        }

        return await this.ChangeAccountAsync(accountId, removesAdmin: role != AccountRoles.Admin, async account =>
        {
            var result = await this.userManager.RemoveFromRolesAsync(account, await this.userManager.GetRolesAsync(account));
            if (result.Succeeded && role is not null)
            {
                result = await this.userManager.AddToRoleAsync(account, role);
            }

            // changing the security stamp invalidates existing sessions
            return result.Succeeded ? await this.userManager.UpdateSecurityStampAsync(account) : result;
        });
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> CreateAccountAsync(string username, string password, string role)
    {
        using var transaction = CreateTransaction();
        var result = await this.CreateLocalAccountAsync(username, password, role);
        if (result.Succeeded)
        {
            transaction.Complete();
        }

        return result;
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> UpdateAccountAsync(ClaimsPrincipal principal, Guid accountId, string username)
    {
        var account = await this.userManager.FindByIdAsync(accountId.ToString());
        if (account is null)
        {
            return AccountNotFound();
        }

        if (account.UserName == username)
        {
            return IdentityResult.Success;
        }

        if (!await this.userManager.HasPasswordAsync(account))
        {
            return Failed("ExternalUsername", "The username of this account is managed by its external provider.");
        }

        // this also changes the security stamp
        var result = await this.userManager.SetUserNameAsync(account, username);
        if (result.Succeeded && this.IsOwnAccount(principal, accountId))
        {
            await this.signInManager.RefreshSignInAsync(account);
        }

        return result;
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> SetDisabledAsync(ClaimsPrincipal principal, Guid accountId, bool disabled)
    {
        if (this.IsOwnAccount(principal, accountId))
        {
            return Failed("CannotDisableOwnAccount", "You cannot disable or enable your own account.");
        }

        return await this.ChangeAccountAsync(accountId, removesAdmin: disabled, async account =>
        {
            if (IsDisabled(account) == disabled)
            {
                return IdentityResult.Success;
            }

            var result = await this.userManager.SetLockoutEndDateAsync(account, disabled ? DisabledLockoutEnd : null);
            return result.Succeeded ? await this.userManager.UpdateSecurityStampAsync(account) : result;
        });
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> ResetPasswordAsync(ClaimsPrincipal principal, Guid accountId, string newPassword)
    {
        if (this.IsOwnAccount(principal, accountId))
        {
            return Failed("CannotResetOwnPassword", "Change your own password with your current password instead.");
        }

        return await this.ChangeAccountAsync(accountId, removesAdmin: false, async account =>
        {
            if (!await this.userManager.HasPasswordAsync(account))
            {
                return NoLocalPassword();
            }

            // both also change the security stamp
            var result = await this.userManager.RemovePasswordAsync(account);
            if (result.Succeeded)
            {
                result = await this.userManager.AddPasswordAsync(account, newPassword);
            }

            // unlock the account after too many failed logins, but keep it disabled
            if (result.Succeeded && !IsDisabled(account))
            {
                result = await this.userManager.SetLockoutEndDateAsync(account, null);
            }

            return result.Succeeded ? await this.userManager.ResetAccessFailedCountAsync(account) : result;
        });
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> DeleteAccountAsync(ClaimsPrincipal principal, Guid accountId)
    {
        if (this.IsOwnAccount(principal, accountId))
        {
            return Failed("CannotDeleteOwnAccount", "You cannot delete your own account.");
        }

        return await this.ChangeAccountAsync(accountId, removesAdmin: true, this.userManager.DeleteAsync);
    }

    /// <inheritdoc/>
    public async Task<IdentityResult> ChangePasswordAsync(ClaimsPrincipal principal, string currentPassword, string newPassword)
    {
        var account = await this.userManager.GetUserAsync(principal);
        if (account is null)
        {
            return AccountNotFound();
        }

        if (!await this.userManager.HasPasswordAsync(account))
        {
            return NoLocalPassword();
        }

        // count failed attempts, otherwise a stolen session could be used to guess the password
        if (!(await this.CheckPasswordAsync(account, currentPassword)).Succeeded)
        {
            return Failed("PasswordMismatch", "The current password is wrong, or the account is temporarily locked.");
        }

        // this also changes the security stamp, so only the current session stays logged in
        var result = await this.userManager.ChangePasswordAsync(account, currentPassword, newPassword);
        if (result.Succeeded)
        {
            await this.signInManager.RefreshSignInAsync(account);
        }

        return result;
    }

    private static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static IdentityResult ApprovalPending() =>
        Failed("ApprovalPending", "An administrator must approve this account before it can be used.");

    private static IdentityResult AccountNotFound() => Failed("AccountNotFound", "The account does not exist.");

    private static IdentityResult NoLocalPassword() =>
        Failed("NoLocalPassword", "This account logs in with an external provider and has no password in KapitelShelf.");

    private static bool IsDisabled(IdentityUser<Guid> account) => account.LockoutEnd == DisabledLockoutEnd;

    private static string AppLoginKey(string code) => $"AppLogin:{code}";

    private static IdentityResult ExternalLoginExpired() => Failed("ExternalLoginFailed", "The external login was cancelled or has expired.");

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
            IsDisabled = x.LockoutEnd == DisabledLockoutEnd,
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

    private bool IsOwnAccount(ClaimsPrincipal principal, Guid accountId) => this.userManager.GetUserId(principal) == accountId.ToString();

    /// <summary>
    /// Change an account, but never remove the last active administrator.
    /// </summary>
    /// <param name="accountId">The id of the account to change.</param>
    /// <param name="removesAdmin">Whether the account is no active administrator after the change.</param>
    /// <param name="change">The change, it is rolled back if it fails.</param>
    /// <returns>The result.</returns>
    private async Task<IdentityResult> ChangeAccountAsync(Guid accountId, bool removesAdmin, Func<IdentityUser<Guid>, Task<IdentityResult>> change)
    {
        using var transaction = CreateTransaction();
        await using var context = await this.dbContextFactory.CreateDbContextAsync();

        if (removesAdmin)
        {
            // lock the role until the transaction ends, otherwise two administrators could remove each other at the same time
            var adminRole = context.Roles.Where(x => x.Name == AccountRoles.Admin);
            await adminRole.ExecuteUpdateAsync(x => x.SetProperty(y => y.Name, y => y.Name));

            var activeAdmins = await context.UserRoles
                .Where(x => adminRole.Any(y => y.Id == x.RoleId))
                .Join(context.Users, x => x.UserId, x => x.Id, (_, x) => x)
                .Where(x => x.LockoutEnd == null || x.LockoutEnd != DisabledLockoutEnd)
                .Select(x => x.Id)
                .ToListAsync();

            if (activeAdmins.Count == 1 && activeAdmins[0] == accountId)
            {
                return Failed("LastAdministrator", "The last active administrator cannot be deleted, disabled or demoted.");
            }
        }

        var account = await this.userManager.FindByIdAsync(accountId.ToString());
        if (account is null)
        {
            return AccountNotFound();
        }

        var result = await change(account);
        if (result.Succeeded)
        {
            transaction.Complete();
        }

        return result;
    }

    private async Task<IdentityResult> CreateLocalAccountAsync(string username, string password, string role)
    {
        var account = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = username,
        };
        var result = await this.userManager.CreateAsync(account, password);
        return result.Succeeded ? await this.userManager.AddToRoleAsync(account, role) : result;
    }

    private async Task<(IdentityResult Result, string? Username)> CreateExternalAccountAsync(ExternalLoginInfo login)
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

        return (result, account.UserName);
    }

    private async Task<ExternalLoginInfo?> TakeExternalLoginAsync()
    {
        var login = await this.signInManager.GetExternalLoginInfoAsync();
        if (login is not null)
        {
            // the external cookie is only needed once
            await this.signInManager.Context.SignOutAsync(IdentityConstants.ExternalScheme);
        }

        return login;
    }

    private async Task<IdentityResult> ExternalLoginAsync(ExternalLoginInfo login)
    {
        if (await this.IsSetupRequiredAsync())
        {
            return Failed("SetupRequired", "The first administrator must be created before using an external login.");
        }

        var account = await this.userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey);
        if (account is null)
        {
            var (result, username) = await this.CreateExternalAccountAsync(login);
            if (!result.Succeeded)
            {
                return result;
            }

            // profiles are not linked to accounts, so this cannot be limited to administrators
            _ = this.notifications.AddNotification(
                "AccountWaitingForApproval",
                messageArgs: [username!, login.ProviderDisplayName ?? login.LoginProvider],
                type: NotificationTypeDto.Info,
                severity: NotificationSeverityDto.High,
                source: "Accounts");
            return ApprovalPending();
        }

        if (IsDisabled(account))
        {
            return Failed("AccountDisabled", "The account is disabled.");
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
        var properties = new AuthenticationProperties { IsPersistent = true };
        properties.SetString(ExternalProviderKey, login.LoginProvider);
        properties.StoreTokens(login.AuthenticationTokens ?? []);
        await this.signInManager.SignInAsync(account, properties, login.LoginProvider);
        return IdentityResult.Success;
    }
}
