// <copyright file="AccountsLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Cryptography;
using System.Text;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.Internal;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Api.Logic;

/// <summary>
/// Initial administrator setup and password verification.
/// </summary>
public sealed class AccountsLogic(
    KapitelShelfDBContext dbContext,
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager)
{
    internal Task<SignInResult> CheckPasswordAsync(IdentityUser<Guid> account, string password) => signInManager.CheckPasswordSignInAsync(account, password, lockoutOnFailure: true);

    internal async Task InitializeSetupAsync(string? configuredCode, string dataDirectory)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var setup = await this.LockSetupAsync();
        if (setup.Completed)
        {
            return;
        }

        if (await dbContext.Users.AnyAsync())
        {
            // users already created, setup is complete
            setup.Completed = true;
            setup.CodeHash = null;
        }
        else if (!string.IsNullOrEmpty(configuredCode))
        {
            // use setup code configured in appsettings or via environment variable
            if (configuredCode.Length is < 32 or > 256 || configuredCode.Trim() != configuredCode)
            {
                throw new InvalidOperationException("'KapitelShelf.SetupCode' must contain 32 to 256 characters.");
            }

            setup.CodeHash = Digest(configuredCode);
        }
        else if (setup.CodeHash is null)
        {
            // create random setup code and store as file in data dir
            Directory.CreateDirectory(dataDirectory);
            var path = Path.Combine(dataDirectory, "admin-setup-code.txt");
            var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            var temporaryPath = Path.Combine(dataDirectory, Path.GetRandomFileName());
            await using (var file = new FileStream(temporaryPath, options))
            {
                await file.WriteAsync(Encoding.UTF8.GetBytes(code));
            }

            // Replace a stale setup file left by a previous database or interrupted initialization.
            File.Move(temporaryPath, path, overwrite: true);
            setup.CodeHash = Digest(code);
        }

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    internal async Task<bool> IsSetupRequiredAsync() =>
        await dbContext.Set<AdminSetupModel>().AnyAsync(x => !x.Completed && x.CodeHash != null)
        && !await dbContext.Users.AnyAsync();

    internal async Task<IdentityResult> CreateAdminAsync(string username, string password, string code)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var setup = await this.LockSetupAsync();
        if (setup.Completed || await dbContext.Users.AnyAsync())
        {
            return IdentityResult.Failed(new IdentityError { Code = "AccountsAlreadyExist", Description = "Administrator setup has already been completed." });
        }

        if (setup.CodeHash is null || !CryptographicOperations.FixedTimeEquals(setup.CodeHash, Digest(code)))
        {
            return IdentityResult.Failed(new IdentityError { Code = "InvalidSetupCode", Description = "The setup code is invalid." });
        }

        var account = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = username,
        };
        var result = await userManager.CreateAsync(account, password);
        if (!result.Succeeded)
        {
            return result;
        }

        result = await userManager.AddToRoleAsync(account, AccountRoles.Admin);
        if (result.Succeeded)
        {
            setup.Completed = true;
            setup.CodeHash = null;
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        return result;
    }

    private static byte[] Digest(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));

    /// <summary>
    /// Lock the database row for a transaction to enforce single setup completion.
    /// </summary>
    /// <returns>A task.</returns>
    private Task<AdminSetupModel> LockSetupAsync() => dbContext.Set<AdminSetupModel>()
        .FromSqlRaw("SELECT * FROM \"AdminSetup\" WHERE \"Id\" = 1 FOR UPDATE")
        .SingleAsync();
}
