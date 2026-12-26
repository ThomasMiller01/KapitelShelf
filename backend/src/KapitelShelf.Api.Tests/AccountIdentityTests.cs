// <copyright file="AccountIdentityTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.Controllers;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.Internal;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests;

/// <summary>
/// Exercises the actual PostgreSQL upgrade and Identity stores.
/// </summary>
[TestFixture]
public class AccountIdentityTests
{
    /// <summary>
    /// Verifies setup, profile preservation and password checks.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpgradeAndSetup_PreservesProfileAndLocksOutAccount()
    {
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:16.8").Build();
        await postgres.StartAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContextFactory<KapitelShelfDBContext>(options =>
            options.UseNpgsql(postgres.GetConnectionString(), sql => sql.MigrationsAssembly("KapitelShelf.Data.Migrations")));
        services.AddAuthentication();
        services.AddIdentityCore<IdentityUser<Guid>>(options =>
        {
            options.Password.RequiredLength = 15;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<KapitelShelfDBContext>().AddSignInManager();
        services.AddSingleton(Substitute.For<INotificationsLogic>());
        services.AddScoped<IAccountsLogic, AccountsLogic>();
        await using var provider = services.BuildServiceProvider();
        var profile = new UserModel { Id = Guid.NewGuid(), Username = "reader" };
        await using (var scope = provider.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<KapitelShelfDBContext>();
            await database.GetService<IMigrator>().MigrateAsync("20261220080651_CacheWatchlistProviderDetails");
            await database.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"Users\" (\"Id\", \"Username\", \"Color\", \"Image\") VALUES ({profile.Id}, {profile.Username}, {profile.Color}, {(int)profile.Image})");
            await database.Database.MigrateAsync();
            Assert.That(await database.Users.AnyAsync(), Is.False);
        }

        const string code = "test-setup-code-for-the-deployment-12345";
        const string password = "a long test passphrase";
        async Task<bool> IsAvailableAsync()
        {
            await using var scope = provider.CreateAsyncScope();
            var controller = ActivatorUtilities.CreateInstance<SetupController>(scope.ServiceProvider);
            return (await controller.Required()).Value;
        }

        async Task<IActionResult> SetupAsync(string name, string secret, string supplied = code)
        {
            await using var scope = provider.CreateAsyncScope();
            var controller = ActivatorUtilities.CreateInstance<SetupController>(scope.ServiceProvider);
            return await controller.Setup(new SetupDTO { Username = name, Password = secret, Code = supplied });
        }

        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, "admin-setup-code.txt");
        async Task InitializeAsync(string? value)
        {
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IAccountsLogic>().InitializeSetupAsync(value, directory.FullName);
        }

        try
        {
            await Task.WhenAll(InitializeAsync(null), InitializeAsync(null));
            var generated = await File.ReadAllTextAsync(path);
            await InitializeAsync(null);
            Assert.That(await SetupAsync("reader", "short", generated), Is.TypeOf<BadRequestObjectResult>());
            await InitializeAsync(code);
            Assert.That(await SetupAsync("reader", password, generated), Is.TypeOf<ObjectResult>().With.Property("StatusCode").EqualTo(403));
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await IsAvailableAsync(), Is.True);
            Assert.That(await SetupAsync("reader", password, supplied: "wrong"), Is.TypeOf<ObjectResult>().With.Property("StatusCode").EqualTo(403));
            Assert.That(await SetupAsync("reader", "short"), Is.TypeOf<BadRequestObjectResult>());
        });

        var validation = (BadRequestObjectResult)await SetupAsync("reader", "short");
        var forbidden = (ObjectResult)await SetupAsync("reader", password, "wrong");
        Assert.Multiple(() =>
        {
            Assert.That((IEnumerable<IdentityError>)validation.Value!, Has.Some.Matches<IdentityError>(error => error.Code == "PasswordTooShort" && !string.IsNullOrEmpty(error.Description)));
            Assert.That((IEnumerable<IdentityError>)forbidden.Value!, Has.Some.Matches<IdentityError>(error => error.Code == "InvalidSetupCode" && !string.IsNullOrEmpty(error.Description)));
        });

        var attempts = await Task.WhenAll(SetupAsync("reader", password), SetupAsync("another", password));
        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await IsAvailableAsync(), Is.False);
            Assert.That(attempts.OfType<NoContentResult>().Count(), Is.EqualTo(1));
            Assert.That(await SetupAsync("third", password), Is.TypeOf<ConflictObjectResult>());
        });

        var conflict = (ConflictObjectResult)await SetupAsync("third", password);
        Assert.That((IEnumerable<IdentityError>)conflict.Value!, Has.Some.Matches<IdentityError>(error => error.Code == "AccountsAlreadyExist" && !string.IsNullOrEmpty(error.Description)));

        await using var check = provider.CreateAsyncScope();
        var db = check.ServiceProvider.GetRequiredService<KapitelShelfDBContext>();
        var users = check.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var accounts = check.ServiceProvider.GetRequiredService<IAccountsLogic>();
        var account = await db.Users.SingleAsync();
        var setup = await db.Set<AdminSetupModel>().SingleAsync();
        await Assert.MultipleAsync(async () =>
        {
            Assert.That((await db.Profiles.SingleAsync()).Id, Is.EqualTo(profile.Id));
            Assert.That((await db.Profiles.SingleAsync()).Username, Is.EqualTo("reader"));
            Assert.That(setup.Completed, Is.True);
            Assert.That(setup.CodeHash, Is.Null);
            Assert.That(account.Id, Is.Not.EqualTo(profile.Id));
            Assert.That(account.PasswordHash, Is.Not.Null.And.Not.EqualTo(password));
            Assert.That(await db.Roles.Select(role => role.Name).ToListAsync(), Is.EquivalentTo(new List<string> { "Admin", "User" }));
            Assert.That(await users.IsInRoleAsync(account, AccountRoles.Admin), Is.True);
            Assert.That((await accounts.CheckPasswordAsync(account, password)).Succeeded, Is.True);
        });
        for (var index = 0; index < 5; index++)
        {
            Assert.That((await accounts.CheckPasswordAsync(account, "wrong")).Succeeded, Is.False);
        }

        Assert.That((await accounts.CheckPasswordAsync(account, password)).IsLockedOut, Is.True);
    }
}
