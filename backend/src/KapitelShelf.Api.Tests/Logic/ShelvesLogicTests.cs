// <copyright file="ShelvesLogicTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.User;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Unit tests for the ShelvesLogic class.
/// </summary>
[TestFixture]
public class ShelvesLogicTests
{
    private PostgreSqlContainer postgres;

    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private INotificationsLogic notifications;
    private ShelvesLogic testee;

    private Guid owner;
    private Guid member;
    private Guid stranger;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16.8")
            .WithDatabase("kapitelshelf")
            .WithUsername("kapitelshelf")
            .WithPassword("kapitelshelf")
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
    /// Sets up the testee and new users before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        var dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new KapitelShelfDBContext(this.dbOptions)));

        this.notifications = Substitute.For<INotificationsLogic>();
        this.testee = new ShelvesLogic(dbContextFactory, Testhelper.CreateMapper(), this.notifications);

        this.owner = await this.InsertUserAsync("Owner");
        this.member = await this.InsertUserAsync("Member");
        this.stranger = await this.InsertUserAsync("Stranger");
    }

    /// <summary>
    /// Tests CreateShelfAsync trims and returns the shelf, which only its owner sees.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateShelfAsync_CreatesPrivateShelf()
    {
        var shelf = await this.testee.CreateShelfAsync(this.owner, new CreateOrUpdateShelfDTO { Name = " LitRPG ", Description = " " });

        Assert.That(shelf, Is.Not.Null);
        Assert.Multiple(async () =>
        {
            Assert.That(shelf!.Name, Is.EqualTo("LitRPG"));
            Assert.That(shelf.Description, Is.Null);
            Assert.That(shelf.Owner.Id, Is.EqualTo(this.owner));
            Assert.That(shelf.Members, Is.Empty);
            Assert.That(await this.testee.GetShelvesAsync(this.owner), Has.Count.EqualTo(1));
            Assert.That(await this.testee.GetShelvesAsync(this.stranger), Is.Empty);
        });
    }

    /// <summary>
    /// Tests CreateShelfAsync validates the owner and name.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateShelfAsync_ValidatesInput()
    {
        Assert.Multiple(async () =>
        {
            Assert.That(await this.testee.CreateShelfAsync(Guid.NewGuid(), new CreateOrUpdateShelfDTO { Name = "Shelf" }), Is.Null);
            await Assert.ThrowsAsync<ArgumentException>(() => this.testee.CreateShelfAsync(this.owner, new CreateOrUpdateShelfDTO { Name = " " }));
        });
    }

    /// <summary>
    /// Tests that a name can only be used once per owner.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ShelfName_IsUniquePerOwner()
    {
        await this.CreateShelfAsync("Read next");
        var other = await this.CreateShelfAsync("Other");

        var createException = await Assert.ThrowsAsync<InvalidOperationException>(() => this.CreateShelfAsync("read NEXT"));
        var updateException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => this.testee.UpdateShelfAsync(other, this.owner, new CreateOrUpdateShelfDTO { Name = "Read next" }));

        Assert.Multiple(async () =>
        {
            Assert.That(createException!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
            Assert.That(updateException!.Message, Is.EqualTo(StaticConstants.DuplicateExceptionKey));
            Assert.That(await this.testee.CreateShelfAsync(this.member, new CreateOrUpdateShelfDTO { Name = "Read next" }), Is.Not.Null);
        });
    }

    /// <summary>
    /// Tests UpdateShelfAsync updates the details and allows to keep the name.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateShelfAsync_UpdatesDetails()
    {
        var shelfId = await this.CreateShelfAsync("Shelf");

        var kept = await this.testee.UpdateShelfAsync(shelfId, this.owner, new CreateOrUpdateShelfDTO { Name = "Shelf", Description = "Text" });
        var renamed = await this.testee.UpdateShelfAsync(shelfId, this.owner, new CreateOrUpdateShelfDTO { Name = "Renamed" });

        Assert.Multiple(() =>
        {
            Assert.That(kept!.Description, Is.EqualTo("Text"));
            Assert.That(renamed!.Name, Is.EqualTo("Renamed"));
            Assert.That(renamed.Description, Is.Null);
        });
    }

    /// <summary>
    /// Tests DeleteShelfAsync keeps the series.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteShelfAsync_KeepsSeries()
    {
        var shelfId = await this.CreateSharedShelfAsync();
        var seriesIds = await this.InsertSeriesAsync(1);
        await this.testee.AddSeriesAsync(shelfId, this.owner, seriesIds[0]);

        Assert.That(await this.testee.DeleteShelfAsync(shelfId, this.owner), Is.True);

        using var context = new KapitelShelfDBContext(this.dbOptions);
        Assert.Multiple(async () =>
        {
            Assert.That(await context.Series.AnyAsync(x => x.Id == seriesIds[0]), Is.True);
            Assert.That(await context.ShelfSeries.AnyAsync(x => x.ShelfId == shelfId), Is.False);
            Assert.That(await this.testee.GetShelvesAsync(this.member), Is.Empty);
        });
    }

    /// <summary>
    /// Tests AddMemberAsync shares the shelf and notifies the member only once.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddMemberAsync_SharesShelfAndNotifiesOnce()
    {
        var shelfId = await this.CreateShelfAsync("Family favorites");

        Assert.Multiple(async () =>
        {
            Assert.That(await this.testee.AddMemberAsync(shelfId, this.owner, this.member), Is.True);
            Assert.That(await this.testee.AddMemberAsync(shelfId, this.owner, this.member), Is.True);
            Assert.That(await this.testee.AddMemberAsync(shelfId, this.owner, this.owner), Is.True);
            Assert.That(await this.testee.AddMemberAsync(shelfId, this.owner, Guid.NewGuid()), Is.False);
        });

        var shelf = (await this.testee.GetShelvesAsync(this.member)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(shelf.Owner.Id, Is.EqualTo(this.owner));
            Assert.That(shelf.Members.Select(x => x.Id), Is.EqualTo(new[] { this.member }));
        });

        Assert.That(this.notifications.ReceivedCalls().Count(), Is.EqualTo(1));
        await this.notifications.Received(1).AddNotification(
            "ShelfShared",
            Arg.Any<object[]>(),
            Arg.Any<object[]>(),
            type: NotificationTypeDto.Info,
            severity: NotificationSeverityDto.Low,
            source: "Shelves",
            userId: this.member,
            disableAutoGrouping: true,
            link: $"/library/shelves/{shelfId}");
    }

    /// <summary>
    /// Tests members can edit the series, but not manage the shelf.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Member_CanEditSeriesButNotManageShelf()
    {
        var shelfId = await this.CreateSharedShelfAsync();
        await this.testee.AddMemberAsync(shelfId, this.owner, this.stranger);
        var seriesIds = await this.InsertSeriesAsync(2);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.testee.AddSeriesAsync(shelfId, this.member, seriesIds[0]), Is.True);
            Assert.That(await this.testee.AddSeriesAsync(shelfId, this.member, seriesIds[1]), Is.True);
            Assert.That(await this.testee.MoveSeriesAsync(shelfId, this.member, seriesIds[1], 0), Is.True);
            Assert.That(await this.GetSeriesIdsAsync(shelfId), Is.EqualTo(new[] { seriesIds[1], seriesIds[0] }));
            Assert.That(await this.testee.RemoveSeriesAsync(shelfId, this.member, seriesIds[1]), Is.True);
            Assert.That(await this.GetSeriesIdsAsync(shelfId), Is.EqualTo(new[] { seriesIds[0] }));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => this.testee.UpdateShelfAsync(shelfId, this.member, new CreateOrUpdateShelfDTO { Name = "New" }));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => this.testee.DeleteShelfAsync(shelfId, this.member));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => this.testee.AddMemberAsync(shelfId, this.member, this.stranger));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => this.testee.RemoveMemberAsync(shelfId, this.member, this.stranger));
        });
    }

    /// <summary>
    /// Tests members can leave and be removed by the owner.
    /// </summary>
    /// <param name="leave">Whether the member leaves or is removed.</param>
    /// <returns>A task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task RemoveMemberAsync_RemovesAccess(bool leave)
    {
        var shelfId = await this.CreateSharedShelfAsync();

        Assert.That(await this.testee.RemoveMemberAsync(shelfId, leave ? this.member : this.owner, this.member), Is.True);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.testee.GetShelfByIdAsync(shelfId, this.member), Is.Null);
            Assert.That(await this.testee.GetShelfByIdAsync(shelfId, this.owner), Is.Not.Null);
        });
    }

    /// <summary>
    /// Tests a user, that is neither the owner nor a member, cannot access the shelf.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Stranger_CannotAccessShelf()
    {
        var shelfId = await this.CreateSharedShelfAsync();
        var seriesIds = await this.InsertSeriesAsync(1);
        await this.testee.AddSeriesAsync(shelfId, this.owner, seriesIds[0]);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.testee.GetShelvesAsync(this.stranger, seriesIds[0]), Is.Empty);
            Assert.That(await this.testee.GetShelfByIdAsync(shelfId, this.stranger), Is.Null);
            Assert.That(await this.testee.GetSeriesAsync(shelfId, this.stranger, 1, 10), Is.Null);
            Assert.That(await this.testee.UpdateShelfAsync(shelfId, this.stranger, new CreateOrUpdateShelfDTO { Name = "New" }), Is.Null);
            Assert.That(await this.testee.DeleteShelfAsync(shelfId, this.stranger), Is.False);
            Assert.That(await this.testee.AddSeriesAsync(shelfId, this.stranger, seriesIds[0]), Is.False);
            Assert.That(await this.testee.MoveSeriesAsync(shelfId, this.stranger, seriesIds[0], 0), Is.False);
            Assert.That(await this.testee.RemoveSeriesAsync(shelfId, this.stranger, seriesIds[0]), Is.False);
            Assert.That(await this.testee.AddMemberAsync(shelfId, this.stranger, this.stranger), Is.False);
            Assert.That(await this.testee.RemoveMemberAsync(shelfId, this.stranger, this.member), Is.False);
            Assert.That(await this.GetSeriesIdsAsync(shelfId), Is.EqualTo(seriesIds));
        });
    }

    /// <summary>
    /// Tests series are only once on a shelf, but can be on several shelves.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddSeriesAsync_AddsSeriesOncePerShelf()
    {
        var first = await this.CreateShelfAsync("First");
        var second = await this.CreateShelfAsync("Second");
        await this.CreateShelfAsync("Third");
        var seriesIds = await this.InsertSeriesAsync(1);

        await this.testee.AddSeriesAsync(first, this.owner, seriesIds[0]);
        await this.testee.AddSeriesAsync(first, this.owner, seriesIds[0]);
        await this.testee.AddSeriesAsync(second, this.owner, seriesIds[0]);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.GetSeriesIdsAsync(first), Is.EqualTo(seriesIds));
            Assert.That((await this.testee.GetShelvesAsync(this.owner, seriesIds[0])).Select(x => x.Id), Is.EqualTo(new[] { first, second }));
            Assert.That(await this.testee.AddSeriesAsync(first, this.owner, Guid.NewGuid()), Is.False);
        });
    }

    /// <summary>
    /// Tests simultaneous changes of several members don't fail or create duplicate positions.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddSeriesAsync_HandlesSimultaneousChanges()
    {
        var shelfId = await this.CreateSharedShelfAsync();
        var seriesIds = await this.InsertSeriesAsync(6);

        await Task.WhenAll(seriesIds
            .SelectMany(x => new[]
            {
                this.testee.AddSeriesAsync(shelfId, this.owner, x),
                this.testee.AddSeriesAsync(shelfId, this.member, x),
            }));

        using var context = new KapitelShelfDBContext(this.dbOptions);
        var positions = await context.ShelfSeries.Where(x => x.ShelfId == shelfId).Select(x => x.Position).ToListAsync();
        Assert.That(positions, Is.EquivalentTo(Enumerable.Range(0, 6)));
    }

    /// <summary>
    /// Tests MoveSeriesAsync moves the series and keeps the order of the others.
    /// </summary>
    /// <param name="from">The index of the series to move.</param>
    /// <param name="to">The new position.</param>
    /// <param name="expected">The expected order.</param>
    /// <returns>A task.</returns>
    [TestCase(0, 2, new[] { 1, 2, 0, 3 })]
    [TestCase(3, 0, new[] { 3, 0, 1, 2 })]
    [TestCase(1, 1, new[] { 0, 1, 2, 3 })]
    [TestCase(1, 99, new[] { 0, 2, 3, 1 })]
    [TestCase(1, -1, new[] { 1, 0, 2, 3 })]
    public async Task MoveSeriesAsync_MovesSeries(int from, int to, int[] expected)
    {
        var shelfId = await this.CreateShelfAsync("Shelf");
        var seriesIds = await this.InsertSeriesAsync(4);
        await this.AddSeriesAsync(shelfId, seriesIds);

        Assert.That(await this.testee.MoveSeriesAsync(shelfId, this.owner, seriesIds[from], to), Is.True);

        Assert.Multiple(async () =>
        {
            Assert.That(await this.GetSeriesIdsAsync(shelfId), Is.EqualTo(expected.Select(x => seriesIds[x])));
            Assert.That(await this.testee.MoveSeriesAsync(shelfId, this.owner, Guid.NewGuid(), 0), Is.False);
        });
    }

    /// <summary>
    /// Tests GetSeriesAsync pages the series and the shelf contains the total count and some covers.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Shelf_ReturnsPagedSeriesCountAndCovers()
    {
        var shelfId = await this.CreateShelfAsync("Shelf");
        var seriesIds = await this.InsertSeriesAsync(6);
        await this.AddSeriesAsync(shelfId, seriesIds);

        var page = await this.testee.GetSeriesAsync(shelfId, this.owner, 2, 4);
        var shelf = await this.testee.GetShelfByIdAsync(shelfId, this.owner);

        Assert.Multiple(() =>
        {
            Assert.That(page!.TotalCount, Is.EqualTo(6));
            Assert.That(page.Items.Select(x => x.Id), Is.EqualTo(seriesIds.Skip(4)));
            Assert.That(shelf!.TotalSeries, Is.EqualTo(6));

            // covers are taken from the last volumes
            Assert.That(shelf.CoverBooks, Has.Count.EqualTo(4));
            Assert.That(shelf.CoverBooks.Select(x => x.Title), Is.All.EqualTo("Volume 2"));
            Assert.That(shelf.CoverBooks.Select(x => x.Cover), Has.None.Null);
        });
    }

    /// <summary>
    /// Tests deleting a series removes it from all shelves.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeletingSeries_RemovesItFromShelves()
    {
        var shelfId = await this.CreateShelfAsync("Shelf");
        var seriesIds = await this.InsertSeriesAsync(3);
        await this.AddSeriesAsync(shelfId, seriesIds);

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Series.Remove((await context.Series.FindAsync(seriesIds[1]))!);
            await context.SaveChangesAsync();
        }

        Assert.That(await this.GetSeriesIdsAsync(shelfId), Is.EqualTo(new[] { seriesIds[0], seriesIds[2] }));
    }

    /// <summary>
    /// Tests deleting a user deletes their shelves and removes them from shared ones.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeletingUser_DeletesOwnShelvesAndMemberships()
    {
        var shared = await this.CreateSharedShelfAsync();
        var own = (await this.testee.CreateShelfAsync(this.member, new CreateOrUpdateShelfDTO { Name = "Own" }))!.Id;
        await this.testee.AddMemberAsync(own, this.member, this.owner);

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Remove((await context.Profiles.FindAsync(this.member))!);
            await context.SaveChangesAsync();
        }

        var shelf = (await this.testee.GetShelvesAsync(this.owner)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(shelf.Id, Is.EqualTo(shared));
            Assert.That(shelf.Members, Is.Empty);
        });
    }

    private async Task<Guid> CreateShelfAsync(string name) =>
        (await this.testee.CreateShelfAsync(this.owner, new CreateOrUpdateShelfDTO { Name = name }))!.Id;

    private async Task<Guid> CreateSharedShelfAsync()
    {
        var shelfId = await this.CreateShelfAsync("Shared");
        await this.testee.AddMemberAsync(shelfId, this.owner, this.member);
        return shelfId;
    }

    private async Task AddSeriesAsync(Guid shelfId, List<Guid> seriesIds)
    {
        foreach (var seriesId in seriesIds)
        {
            await this.testee.AddSeriesAsync(shelfId, this.owner, seriesId);
        }
    }

    private async Task<List<Guid>> GetSeriesIdsAsync(Guid shelfId) =>
        (await this.testee.GetSeriesAsync(shelfId, this.owner, 1, 100))!.Items.Select(x => x.Id).ToList();

    private async Task<Guid> InsertUserAsync(string name)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);

        var user = new UserModel { Username = name.Unique() };
        context.Profiles.Add(user);
        await context.SaveChangesAsync();

        return user.Id;
    }

    /// <summary>
    /// Insert series with two books each, the first series has no covers.
    /// </summary>
    private async Task<List<Guid>> InsertSeriesAsync(int count)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);

        var series = Enumerable.Range(0, count)
            .Select(x => new SeriesModel
            {
                Id = Guid.NewGuid(),
                Name = "Series".Unique(),
                Books = Enumerable.Range(1, 2)
                    .Select(number => new BookModel
                    {
                        Title = $"Volume {number}",
                        Description = string.Empty,
                        SeriesNumber = number,
                        Cover = x == 0 ? null : new FileInfoModel { FilePath = "cover.png".Unique(), MimeType = "image/png", Sha256 = string.Empty },
                    })
                    .ToList(),
            })
            .ToList();

        context.Series.AddRange(series);
        await context.SaveChangesAsync();

        return series.Select(x => x.Id).ToList();
    }
}
