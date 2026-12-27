// <copyright file="OneDriveLogicTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.Logic.CloudStorages;
using KapitelShelf.Api.Logic.Interfaces.CloudStorages;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Settings;
using KapitelShelf.Data;
using KapitelShelf.Data.Models.CloudStorage;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic.CloudStorages;

/// <summary>
/// Unit tests for the OneDriveLogic class.
/// </summary>
[TestFixture]
public class OneDriveLogicTests
{
    private const string Email = "owner@example.com";

    private PostgreSqlContainer postgres;
    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private ICloudStoragesLogic baseLogic;
    private OneDriveLogic testee;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder()
            .WithDatabase("kapitelshelf")
            .WithUsername("kapitelshelf")
            .WithPassword("kapitelshelf")
            .WithImage("postgres:16.8")
            .Build();

        await this.postgres.StartAsync();

        this.dbOptions = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;

        using var context = new KapitelShelfDBContext(this.dbOptions);
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Teardown database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup() => await this.postgres.DisposeAsync();

    /// <summary>
    /// Sets up the testee and fakes before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            await context.CloudStorages.ExecuteDeleteAsync();
        }

        var dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(new KapitelShelfDBContext(this.dbOptions)));

        var storage = Substitute.For<ICloudStorage>();
        storage.FullPath(Arg.Any<CloudStorageDTO>(), Arg.Any<string>()).Returns("rclone.conf");

        this.baseLogic = Substitute.For<ICloudStoragesLogic>();
        this.baseLogic.GetConfiguration(CloudTypeDTO.OneDrive)
            .Returns(new CloudConfigurationDTO { OAuthClientId = "client" });

        this.testee = new OneDriveLogic(dbContextFactory, Testhelper.CreateMapper(), new KapitelShelfSettings(), this.baseLogic, storage);
    }

    /// <summary>
    /// Tests GetOAuthUrl lets the user choose the account.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetOAuthUrl_AsksForAccount()
    {
        // Execute
        var url = await this.testee.GetOAuthUrl("http://localhost");

        // Assert
        Assert.That(url, Does.Contain("prompt=select_account"));
    }

    /// <summary>
    /// Tests SaveStorage creates a storage for a new account, without downloading it.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SaveStorage_CreatesStorage_ForNewAccount()
    {
        // Setup
        _ = await this.AddStorage("Books", isDownloaded: true);

        // Execute
        await this.testee.SaveStorage("other@example.com", "Other", "config");

        // Assert
        using var context = new KapitelShelfDBContext(this.dbOptions);
        var storages = await context.CloudStorages.AsNoTracking().ToListAsync();
        Assert.That(storages, Has.Count.EqualTo(2));
        Assert.That(storages.Single(x => x.CloudOwnerEmail == "other@example.com").IsDownloaded, Is.False);
        await this.baseLogic.DidNotReceiveWithAnyArgs().ConfigureDirectory(default, default!);
    }

    /// <summary>
    /// Tests SaveStorage keeps an existing storage downloaded, when signing in with the same account again.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SaveStorage_KeepsDownloaded_ForExistingAccount()
    {
        // Setup
        _ = await this.AddStorage("Books", isDownloaded: true);

        // Execute
        await this.testee.SaveStorage(Email, "New Name", "config");

        // Assert
        using var context = new KapitelShelfDBContext(this.dbOptions);
        var storage = await context.CloudStorages.AsNoTracking().SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(storage.IsDownloaded, Is.True);
            Assert.That(storage.NeedsReAuthentication, Is.False);
            Assert.That(storage.CloudOwnerName, Is.EqualTo("New Name"));
            Assert.That(storage.CloudDirectory, Is.EqualTo("Books"));
        });
        await this.baseLogic.DidNotReceiveWithAnyArgs().ConfigureDirectory(default, default!);
    }

    /// <summary>
    /// Tests SaveStorage starts the download again, when it did not finish before.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SaveStorage_RestartsDownload_WhenNotDownloaded()
    {
        // Setup
        var storageId = await this.AddStorage("Books", isDownloaded: false);

        // Execute
        await this.testee.SaveStorage(Email, "Owner", "config");

        // Assert
        await this.baseLogic.Received(1).ConfigureDirectory(storageId, "Books");
    }

    private async Task<Guid> AddStorage(string directory, bool isDownloaded)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);

        var storage = new CloudStorageModel
        {
            Type = CloudType.OneDrive,
            NeedsReAuthentication = true,
            RCloneConfig = "rclone.conf",
            CloudDirectory = directory,
            CloudOwnerEmail = Email,
            CloudOwnerName = "Owner",
            IsDownloaded = isDownloaded,
        };
        context.CloudStorages.Add(storage);
        await context.SaveChangesAsync();

        return storage.Id;
    }
}
