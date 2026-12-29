// <copyright file="CleanupFinishedTasksTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Tasks;
using KapitelShelf.Api.Tasks.Maintenance;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Quartz;

namespace KapitelShelf.Api.Tests.Tasks.Maintenance;

/// <summary>
/// Unit tests for the CleanupFinishedTask class.
/// </summary>
[TestFixture]
public class CleanupFinishedTasksTests
{
    private ITaskRuntimeDataStore dataStore;
    private ILogger<TaskBase> logger;
    private INotificationsLogic notificationsLogic;
    private ISchedulerFactory schedulerFactory;
    private IScheduler scheduler;
    private CleanupFinishedTasks testee;
    private IJobExecutionContext context;

    /// <summary>
    /// Sets up the testing class.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        this.dataStore = Substitute.For<ITaskRuntimeDataStore>();
        this.logger = Substitute.For<ILogger<TaskBase>>();
        this.notificationsLogic = Substitute.For<INotificationsLogic>();
        this.schedulerFactory = Substitute.For<ISchedulerFactory>();
        this.scheduler = Substitute.For<IScheduler>();
        this.context = Substitute.For<IJobExecutionContext>();

        // setupo job key
        var jobKey = new JobKey("UnitTestJob", "TestGroup");
        var jobDetail = Substitute.For<IJobDetail>();
        jobDetail.Key.Returns(jobKey);
        this.context.JobDetail.Returns(jobDetail);

        this.testee = new CleanupFinishedTasks(this.dataStore, this.logger, this.notificationsLogic, this.schedulerFactory);
    }

    /// <summary>
    /// Cleans up the testing class.
    /// </summary>
    /// <returns>A task.</returns>
    [TearDown]
    public async Task TearDown() => await this.scheduler.DisposeAsync();

    /// <summary>
    /// Tests cleanup preserves durable jobs between one-shot triggers.
    /// </summary>
    /// <param name="durable">Whether the job survives without a trigger.</param>
    /// <returns>A task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ExecuteTask_DeletesOnlyNonDurableJobsWithCompleteTriggers(bool durable)
    {
        // Setup
        var jobKey = new JobKey("Job1", "Group1");
        var job = JobBuilder.Create<CleanupFinishedTasks>().WithIdentity(jobKey).StoreDurably(durable).Build();
        this.scheduler.GetJobDetail(jobKey).Returns(job);
        var triggerKey = new TriggerKey("Trigger1", "Group1");
        var trigger = Substitute.For<ITrigger>();
        trigger.Key.Returns(triggerKey);

        this.schedulerFactory.GetScheduler().Returns(this.scheduler);
        this.SetupJob(jobKey, trigger);
        this.scheduler.GetTriggerState(triggerKey).Returns(TriggerState.Complete);

        // Execute
        await this.testee.ExecuteTask(this.context);

        // Assert
        await this.scheduler.Received(durable ? 0 : 1).DeleteJob(jobKey);
        this.dataStore.Received().SetProgress(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>());
    }

    /// <summary>
    /// Tests ExecuteTask resets error triggers and does not delete if any are not completed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExecuteTask_ResetsErrorTriggersAndDoesNotDeleteIfAnyNotComplete()
    {
        // Setup
        // - One group, one job, one trigger in Error, one in Normal
        var jobKey = new JobKey("Job2", "Group1");
        var triggerKey1 = new TriggerKey("Trigger1", "Group1");
        var triggerKey2 = new TriggerKey("Trigger2", "Group1");

        var trigger1 = Substitute.For<ITrigger>();
        var trigger2 = Substitute.For<ITrigger>();
        trigger1.Key.Returns(triggerKey1);
        trigger2.Key.Returns(triggerKey2);

        this.schedulerFactory.GetScheduler().Returns(this.scheduler);
        this.SetupJob(jobKey, trigger1, trigger2);
        this.scheduler.GetTriggerState(triggerKey1).Returns(TriggerState.Error);
        this.scheduler.GetTriggerState(triggerKey2).Returns(TriggerState.Normal);

        // Execute
        await this.testee.ExecuteTask(this.context);

        // Assert
        await this.scheduler.Received().ResetTriggerFromErrorState(triggerKey1);
        await this.scheduler.DidNotReceive().DeleteJob(jobKey);
        this.dataStore.Received().SetProgress(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>());
    }

    /// <summary>
    /// Tests ExecuteTask skips delete if not all are complete.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExecuteTask_SkipsDeleteIfNotAllComplete()
    {
        // Setup
        // - One group, one job, trigger is not complete
        var jobKey = new JobKey("Job3", "Group1");
        var triggerKey = new TriggerKey("Trigger3", "Group1");
        var trigger = Substitute.For<ITrigger>();
        trigger.Key.Returns(triggerKey);

        this.schedulerFactory.GetScheduler().Returns(this.scheduler);
        this.SetupJob(jobKey, trigger);
        this.scheduler.GetTriggerState(triggerKey).Returns(TriggerState.Normal);

        // Execute
        await this.testee.ExecuteTask(this.context);

        // Assert
        await this.scheduler.DidNotReceive().DeleteJob(jobKey);
    }

    /// <summary>
    /// Tests ExecuteTask handles when there are no jobs or groups.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExecuteTask_HandlesNoJobsOrGroups()
    {
        // Setup
        // - No groups/jobs
        this.schedulerFactory.GetScheduler().Returns(this.scheduler);
        this.scheduler.QueryTriggerGroups(Arg.Any<TriggerGroupQuery>()).Returns(new PagedResult<TriggerGroup>([], false, null));

        // Execute and Assert
        await Assert.DoesNotThrowAsync(async () => await this.testee.ExecuteTask(this.context));
    }

    /// <summary>
    /// Tests that kill completes when called.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Kill_DoesNothing() => await this.testee.Kill();

    /// <summary>
    /// Tests Schedule creates job and trigger.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Schedule_CreatesJobAndTrigger()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();

        // Execute
        var key = await CleanupFinishedTasks.Schedule(scheduler);

        // Assert
        Assert.That(key, Is.Not.Null.And.Not.Empty);
        await scheduler.Received(1).ScheduleJob(
            Arg.Any<IJobDetail>(),
            Arg.Any<IReadOnlyCollection<ITrigger>>(),
            ScheduleJobOptions.Replacing,
            Arg.Any<CancellationToken>());
    }

    private void SetupJob(JobKey jobKey, params ITrigger[] triggers)
    {
        var headers = triggers
            .Select(x => new TriggerHeader(x.Key, jobKey, "trigger", string.Empty, TriggerState.Normal, DateTimeOffset.UtcNow, null, null, null, null, 0, null, null, 0))
            .ToList();

        this.scheduler.QueryTriggerGroups(Arg.Any<TriggerGroupQuery>()).Returns(new PagedResult<TriggerGroup>([new TriggerGroup(jobKey.Group, false)], false, null));
        this.scheduler.QueryJobs(Arg.Any<JobQuery>()).Returns(new PagedResult<JobHeader>([new JobHeader(jobKey, string.Empty, "job", false, false, false, false)], false, null));
        this.scheduler.QueryTriggers(Arg.Any<TriggerQuery>()).Returns(new PagedResult<TriggerHeader>(headers, false, null));
        this.scheduler.GetTriggers(Arg.Any<IReadOnlyCollection<TriggerKey>>()).Returns(triggers.ToList());
    }
}
