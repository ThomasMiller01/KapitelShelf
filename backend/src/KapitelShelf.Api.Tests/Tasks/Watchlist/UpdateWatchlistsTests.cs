// <copyright file="UpdateWatchlistsTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.Controllers;
using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Logic.Interfaces.WatchlistScraper;
using KapitelShelf.Api.Resources;
using KapitelShelf.Api.Tasks;
using KapitelShelf.Api.Tasks.Watchlist;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Models.Watchlists;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quartz;
using Quartz.Extensibility;
using Quartz.Impl;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Tasks.Watchlist;

/// <summary>
/// Tests installation-wide refreshes against PostgreSQL.
/// </summary>
[TestFixture]
public class UpdateWatchlistsTests
{
    private PostgreSqlContainer postgres = null!;
    private IDbContextFactory<KapitelShelfDBContext> database = null!;
    private DynamicSettingsManager settings = null!;
    private IWatchlistScraperManager scrapers = null!;
    private WatchlistLogic logic = null!;
    private UpdateWatchlists job = null!;
    private TaskRuntimeDataStore runtime = null!;

    /// <summary>
    /// Starts PostgreSQL and applies the application's migrations.
    /// </summary>
    /// <returns>The setup task.</returns>
    [OneTimeSetUp]
    public async Task StartDatabase()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16").Build();
        await this.postgres.StartAsync();

        var options = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;
        this.database = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        this.database.CreateDbContextAsync(Arg.Any<CancellationToken>()).Returns(_ => Task.FromResult(new KapitelShelfDBContext(options)));

        await using var db = await this.database.CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Releases the PostgreSQL instance.
    /// </summary>
    /// <returns>The cleanup task.</returns>
    [OneTimeTearDown]
    public async Task StopDatabase()
    {
        if (this.postgres is not null)
        {
            await this.postgres.DisposeAsync();
        }
    }

    /// <summary>
    /// Resets refresh state and binds fake providers.
    /// </summary>
    /// <returns>The setup task.</returns>
    [SetUp]
    public async Task Setup()
    {
        await using var db = await this.database.CreateDbContextAsync();
        await db.Watchlist.ExecuteDeleteAsync();
        await db.Settings.ExecuteDeleteAsync();
        var mapper = Testhelper.CreateMapper();
        this.settings = new DynamicSettingsManager(this.database, mapper);
        await this.settings.InitializeOnStartup();

        this.scrapers = Substitute.For<IWatchlistScraperManager>();
        this.runtime = new TaskRuntimeDataStore();
        var notifications = Substitute.For<INotificationsLogic>();
        this.logic = new WatchlistLogic(
            this.database,
            mapper,
            Substitute.For<ISeriesLogic>(),
            Substitute.For<IBooksLogic>(),
            Substitute.For<IBookStorage>(),
            Substitute.For<IMetadataLogic>(),
            this.scrapers,
            notifications,
            NullLogger<WatchlistLogic>.Instance);
        this.job = new UpdateWatchlists(this.runtime, NullLogger<TaskBase>.Instance, notifications, this.settings, this.logic, this.database);
    }

    /// <summary>Manual runs bypass the setting and shared series are checked once.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AutomaticUpdates_RespectSettingAndShareSeries()
    {
        await this.AddSeries("ROOTBOOK00", 2);
        var scraper = FakeProvider("Provider");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(scraper);
        var key = StaticConstants.DynamicSettingWatchlistAutomaticUpdates;
        await this.settings.SetAsync(key, false);
        await this.Run(manual: false);
        await scraper.DidNotReceiveWithAnyArgs().Scrape(default!, default, default!, default, default!, default);
        await this.Run(manual: true);
        await this.Run(manual: true);
        await this.settings.SetAsync(key, true);
        await this.Run(manual: false);

        await scraper.Received(1).Scrape("ROOTBOOK00", Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
        await using var db = await this.database.CreateDbContextAsync();
        var watchlistSettings = await db.Settings.Where(s => s.Key.StartsWith("watchlist.")).Select(s => s.Key).ToListAsync();
        Assert.That(watchlistSettings, Is.EqualTo(new[] { key }));
    }

    /// <summary>Large watchlists rotate through small batches. Manual checks reuse recent work.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ScheduledBatches_AndManualRuns_ShareFreshness()
    {
        await this.settings.SetAsync(StaticConstants.DynamicSettingWatchlistAutomaticUpdates, true);
        var scraper = FakeProvider("Provider");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(scraper);
        for (var index = 0; index < 50; index++)
        {
            await this.AddSeries($"ROOTBOOK{index:00}", 1);
        }

        await this.Run(manual: false);
        await scraper.ReceivedWithAnyArgs(2).Scrape(default!, default, default!, default, default!, default);
        await this.Run(manual: false);
        await scraper.ReceivedWithAnyArgs(4).Scrape(default!, default, default!, default, default!, default);

        await this.Run(manual: true);
        await this.Run(manual: true);
        await scraper.ReceivedWithAnyArgs(50).Scrape(default!, default, default!, default, default!, default);
        await using var db = await this.database.CreateDbContextAsync();
        Assert.That(await db.Watchlist.CountAsync(w => w.LastChecked > DateTime.UtcNow.AddHours(-1)), Is.EqualTo(50));
    }

    /// <summary>Manual checks can refresh a listing early without fetching every book again.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ManualCheck_ReusesReleasedAndRecentlyCheckedDetails()
    {
        var seriesId = await this.AddSeries("ROOTBOOK00", 1);
        await using var db = await this.database.CreateDbContextAsync();
        var watcher = await db.Watchlist.SingleAsync();
        watcher.LastChecked = DateTime.UtcNow.AddHours(-2);
        var released = Volume(seriesId, 2);
        released.ReleaseDate = "01/01/2020 00:00:00";
        var recent = Volume(seriesId, 3);
        recent.DetailsCheckedAt = DateTimeOffset.UtcNow.AddDays(-6);
        var stale = Volume(seriesId, 4);
        stale.DetailsCheckedAt = DateTimeOffset.UtcNow.AddDays(-8);
        db.WatchlistResults.AddRange(released, recent, stale);
        await db.SaveChangesAsync();

        var scraper = FakeProvider("Provider");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(scraper);
        await this.settings.SetAsync(StaticConstants.DynamicSettingWatchlistAutomaticUpdates, true);
        await this.Run(manual: false);
        await scraper.DidNotReceiveWithAnyArgs().Scrape(default!, default, default!, default, default!, default);
        await this.Run(manual: true);
        await scraper.Received().Scrape(
            "ROOTBOOK00",
            null,
            Arg.Is<IEnumerable<string>>(known => known.Contains(released.LocationUrl) &&
                known.Contains(recent.LocationUrl) && !known.Contains(stale.LocationUrl)),
            1,
            Arg.Any<Action<int>>(),
            Arg.Any<CancellationToken>());
    }

    /// <summary>An initial check targets one series and the next scheduled batch skips it.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Schedule_WithSeriesId_ChecksOnlyTheRequestedSeries()
    {
        await this.settings.SetAsync(StaticConstants.DynamicSettingWatchlistAutomaticUpdates, true);
        var seriesId = await this.AddSeries("ROOTBOOK00", 1);
        await this.AddSeries("ROOTBOOK01", 1);
        var scraper = FakeProvider("Provider");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(scraper);

        await using var factory = QuartzSchedulerBuilder.Create().Build();
        var scheduler = await factory.GetScheduler();
        try
        {
            await UpdateWatchlists.Schedule(scheduler);
            await UpdateWatchlists.Schedule(scheduler, seriesId: seriesId);

            var triggers = await scheduler.GetTriggersOfJob(UpdateWatchlists.Key);
            var single = triggers.Single(t => !t.Key.Equals(UpdateWatchlists.AutomaticTrigger));
            new PropertySettingJobFactory().SetObjectProperties(this.job, single.JobDataMap);
            await this.Run(single);
            await scraper.Received(1).Scrape("ROOTBOOK00", Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
            await scraper.DidNotReceive().Scrape("ROOTBOOK01", Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());

            this.job.SeriesId = null;
            var automatic = triggers.Single(t => t.Key.Equals(UpdateWatchlists.AutomaticTrigger));
            await this.Run(automatic, scheduler);
            await scraper.Received(1).Scrape("ROOTBOOK00", Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
            await scraper.Received(1).Scrape("ROOTBOOK01", Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
        }
        finally
        {
            await scheduler.Shutdown();
        }
    }

    /// <summary>Quartz keeps exactly one future check even when the automatic run is skipped.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AutomaticTrigger_SchedulesNextCheckAfterExecution()
    {
        await this.settings.SetAsync(StaticConstants.DynamicSettingWatchlistAutomaticUpdates, false);
        var jobFactory = Substitute.For<IJobFactory>();
        jobFactory.CreateJob(Arg.Any<TriggerFiredBundle>(), Arg.Any<IScheduler>(), Arg.Any<CancellationToken>()).Returns(new JobScope(this.job));
        await using var factory = QuartzSchedulerBuilder.Create(q => q.UseJobFactory(jobFactory)).Build();
        var scheduler = await factory.GetScheduler();
        try
        {
            var listener = new WaitForTaskListener(UpdateWatchlists.Key.ToString());
            scheduler.ListenerManager.AddJobListener(listener);
            await UpdateWatchlists.Schedule(scheduler);
            var trigger = (await scheduler.GetTriggersOfJob(UpdateWatchlists.Key)).Single();
            var now = DateTimeOffset.UtcNow;
            await scheduler.RescheduleJob(trigger.Key, trigger.GetTriggerBuilder().StartNow().Build());
            await scheduler.Start();
            await listener.WaitAsync(5);

            var next = (await scheduler.GetTriggersOfJob(UpdateWatchlists.Key)).Single();
            Assert.Multiple(() =>
            {
                Assert.That(this.runtime.GetFinishedTasks(), Is.Empty);
                Assert.That(next.Key, Is.EqualTo(UpdateWatchlists.AutomaticTrigger));
                Assert.That(next.NextFireTimeUtc, Is.InRange(now.AddMinutes(15), DateTimeOffset.UtcNow.AddMinutes(45)));
                Assert.That(((ISimpleTrigger)next).RepeatCount, Is.Zero);
            });
        }
        finally
        {
            await scheduler.Shutdown();
        }
    }

    /// <summary>Disabled initial checks stay out of finished tasks.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AddedSeries_AutomaticUpdatesDisabled_OmitsHistory()
    {
        await this.settings.SetAsync(StaticConstants.DynamicSettingWatchlistAutomaticUpdates, false);
        this.job.SeriesId = Guid.NewGuid();
        var context = Substitute.For<IJobExecutionContext>();
        context.JobDetail.Returns(JobBuilder.Create<UpdateWatchlists>().WithIdentity(UpdateWatchlists.Key).Build());
        context.Trigger.Returns(TriggerBuilder.Create().Build());
        await this.job.Execute(context);
        Assert.That(this.runtime.GetFinishedTasks(), Is.Empty);
    }

    /// <summary>Concurrent requests use one pending trigger and the same non-concurrent job.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ManualRequests_ShareOneQuartzTrigger()
    {
        await using var factory = QuartzSchedulerBuilder.Create().Build();
        var scheduler = await factory.GetScheduler();
        try
        {
            await UpdateWatchlists.Schedule(scheduler);
            var controller = new WatchlistController(
                NullLogger<WatchlistController>.Instance, Substitute.For<IWatchlistLogic>(), factory);
            await Task.WhenAll(controller.Refresh(CancellationToken.None), controller.Refresh(CancellationToken.None));

            var job = await scheduler.GetJobDetail(UpdateWatchlists.Key);
            await Assert.MultipleAsync(async () =>
            {
                Assert.That(job!.ConcurrentExecutionDisallowed, Is.True);
                Assert.That(await scheduler.GetTriggersOfJob(UpdateWatchlists.Key), Has.Count.EqualTo(2));
            });
        }
        finally
        {
            await scheduler.Shutdown();
        }
    }

    /// <summary>Failed checks leave existing data intact and allow other providers to finish.</summary>
    /// <param name="limited">Whether a retry deadline is supplied.</param>
    /// <returns>The test task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ProviderIssue_PreservesResultsAndAllowsOtherProviders(bool limited)
    {
        var id = await this.AddSeries("ROOTBOOK00", 1);
        var healthy = FakeProvider("Healthy");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(healthy);
        await this.Run(manual: true);
        await this.AddSeries("ROOTBOOK01", 1);
        await this.AddSeries("ROOTBOOK02", 1);
        var unavailable = FakeProvider("Unavailable");
        var retry = DateTimeOffset.UtcNow.AddMinutes(10);
        unavailable.Scrape(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<WatchlistScrapeResultDTO>(limited ? new WatchlistProviderDeferredException(retry) : new HttpRequestException()));
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(unavailable, healthy);

        var context = Substitute.For<IJobExecutionContext>();
        context.JobDetail.Returns(JobBuilder.Create<UpdateWatchlists>().WithIdentity(UpdateWatchlists.Key).Build());
        context.Trigger.Returns(TriggerBuilder.Create().WithIdentity(UpdateWatchlists.ManualTrigger).Build());
        await this.job.Execute(context);
        var finished = this.runtime.GetFinishedTasks().Single();
        Assert.Multiple(() =>
        {
            Assert.That(finished.Description, Does.Contain("Unavailable"));
            var expected = limited
                ? "deferred. Retry: {{datetime:" + retry.UtcDateTime.ToString("s", System.Globalization.CultureInfo.InvariantCulture) + "Z}}."
                : "failed. Could not reach the provider.";
            Assert.That(finished.Description, Does.Contain(expected));
        });
        if (limited)
        {
            this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(unavailable);
            await this.Run(manual: true);
            await unavailable.Received(1).Scrape(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
            Assert.That(this.logic.ProviderIssues.Single().RetryAt, Is.EqualTo(retry));
        }

        await using var db = await this.database.CreateDbContextAsync();
        await Assert.MultipleAsync(async () =>
        {
            Assert.That(await db.WatchlistResults.AnyAsync(x => x.SeriesId == id), Is.True);
            Assert.That(await db.Watchlist.CountAsync(), Is.EqualTo(3));
        });
        await healthy.Received(2).Scrape(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Only a running manual refresh prevents another manual request.</summary>
    /// <param name="manual">Whether the active check was started manually.</param>
    /// <returns>The test task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ManualRequests_QueueBehindAutomaticChecks(bool manual)
    {
        var factory = Substitute.For<ISchedulerFactory>();
        var scheduler = Substitute.For<IScheduler>();
        factory.GetScheduler().Returns(scheduler);
        var key = manual ? UpdateWatchlists.ManualTrigger : UpdateWatchlists.AutomaticTrigger;
        var active = new FireInstance("run", key, UpdateWatchlists.Key, "node", FireInstanceState.Executing, DateTimeOffset.UtcNow, null, null);
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(new PagedResult<FireInstance>([active], false, null));
        var controller = new WatchlistController(NullLogger<WatchlistController>.Instance, this.logic, factory);

        await controller.Refresh(CancellationToken.None);

        await scheduler.Received(manual ? 0 : 1).ScheduleJob(Arg.Any<ITrigger>(), Arg.Any<ScheduleJobOptions>(), Arg.Any<CancellationToken>());
    }

    /// <summary>Blank or missing fields never clear previously fetched values.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task IncompleteResults_KeepPreviousDetails()
    {
        var id = await this.AddSeries("ROOTBOOK00", 1);
        await using var db = await this.database.CreateDbContextAsync();
        var volume = Volume(id, 2);
        volume.Description = "Original";
        volume.Authors = ["Author"];
        volume.Pages = 250;
        db.WatchlistResults.Add(volume);
        await db.SaveChangesAsync();
        var provider = FakeProvider("Provider");
        this.scrapers.GetScraper(LocationTypeDTO.Kindle).Returns(provider);

        await this.Run(manual: true);
        await db.Entry(volume).ReloadAsync();
        Assert.Multiple(() =>
        {
            Assert.That(volume.Description, Is.EqualTo("Original"));
            Assert.That(volume.Authors.Single(), Is.EqualTo("Author"));
            Assert.That(volume.Pages, Is.EqualTo(250));
        });
    }

    private static IWatchlistScraper FakeProvider(string provider)
    {
        var scraper = Substitute.For<IWatchlistScraper>();
        scraper.Provider.Returns(provider);
        scraper.Scrape(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<IEnumerable<string>>(), Arg.Any<int>(), Arg.Any<Action<int>>(), Arg.Any<CancellationToken>())
            .Returns(_ => new WatchlistScrapeResultDTO(null, [Volume(Guid.Empty, 2)]));
        return scraper;
    }

    private Task Run(bool manual)
    {
        var key = manual ? UpdateWatchlists.ManualTrigger : new TriggerKey("daily");
        return this.Run(TriggerBuilder.Create().WithIdentity(key).Build());
    }

    private Task Run(ITrigger trigger, IScheduler? scheduler = null)
    {
        var context = Substitute.For<IJobExecutionContext>();
        context.JobDetail.Returns(JobBuilder.Create<UpdateWatchlists>().WithIdentity(UpdateWatchlists.Key).Build());
        context.Trigger.Returns(trigger);
        if (scheduler is not null)
        {
            context.Scheduler.Returns(scheduler);
        }

        return this.job.ExecuteTask(context);
    }

    private static WatchlistResultModel Volume(Guid seriesId, int number) => new()
    {
        SeriesId = seriesId,
        Title = $"Volume {number}",
        Volume = number,
        LocationType = LocationType.Kindle,
        LocationUrl = $"Location-{number}",
    };

    private async Task<Guid> AddSeries(string source, int watchers)
    {
        await using var db = await this.database.CreateDbContextAsync();
        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series".Unique(),
            Books =
            [
                new BookModel
                {
                    Id = Guid.NewGuid(),
                    Title = "Owned volume",
                    Description = string.Empty,
                    SeriesNumber = 1,
                    Location = new LocationModel { Type = LocationType.Kindle, Url = source },
                },
            ],
        };
        db.Series.Add(series);
        for (var index = 0; index < watchers; index++)
        {
            var user = new UserModel { Id = Guid.NewGuid(), Username = "User".Unique() };
            db.Profiles.Add(user);
            db.Watchlist.Add(new WatchlistModel { Id = Guid.NewGuid(), SeriesId = series.Id, UserId = user.Id });
        }

        await db.SaveChangesAsync();
        return series.Id;
    }
}
