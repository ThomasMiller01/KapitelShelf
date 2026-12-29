// <copyright file="TaskBaseTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Tasks;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Tasks;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Quartz;

namespace KapitelShelf.Api.Tests.Tasks;

/// <summary>
/// UnitTests for the TaskBase class.
/// </summary>
[TestFixture]
public class TaskBaseTests
{
    private ITaskRuntimeDataStore dataStore;
    private ILogger<TaskBase> logger;
    private INotificationsLogic notificationsLogic;
    private IJobExecutionContext context;
    private TestTaskBase testee;

    /// <summary>
    /// Tests SetUp configures a valid test instance.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        this.dataStore = Substitute.For<ITaskRuntimeDataStore>();
        this.logger = Substitute.For<ILogger<TaskBase>>();
        this.notificationsLogic = Substitute.For<INotificationsLogic>();
        this.context = Substitute.For<IJobExecutionContext>();

        // job key setup
        var jobKey = new JobKey("UnitTestJob", "TestGroup");
        var jobDetail = Substitute.For<IJobDetail>();
        jobDetail.Key.Returns(jobKey);
        this.context.JobDetail.Returns(jobDetail);

        this.testee = new TestTaskBase(this.dataStore, this.logger, this.notificationsLogic);
    }

    /// <summary>
    /// Tests Execute calls ExecuteTask, manages progress, and calls ClearData.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task Execute_CallsExecuteTaskAndManagesProgressAndCleanup()
    {
        // Setup
        this.testee.OnExecuteTask = _ => Task.CompletedTask;

        // Execute
        await this.testee.Execute(this.context);

        // Assert
        this.dataStore.Received().SetProgress("TestGroup.UnitTestJob", 0);
        this.dataStore.Received().ClearData("TestGroup.UnitTestJob");
        Assert.That(this.testee.ExecuteTaskCalled, Is.True);
    }

    /// <summary>Finished runs remain available even with no Quartz jobs or triggers.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task GetTasks_ShowsEachOneShotRunNewestFirst()
    {
        var store = new TaskRuntimeDataStore();
        var factory = Substitute.For<ISchedulerFactory>();
        var scheduler = Substitute.For<IScheduler>();
        factory.GetScheduler().Returns(scheduler);
        scheduler.QueryJobGroups(Arg.Any<JobGroupQuery>()).Returns(new PagedResult<JobGroup>([], false, null));
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(Runs());
        var logic = new TasksLogic(Testhelper.CreateMapper(), factory, store);
        this.context.Trigger.Returns(TriggerBuilder.Create().StartNow().Build());

        var task = new TestTaskBase(store, this.logger, this.notificationsLogic);
        await task.Execute(this.context);
        task.OnExecuteTask = _ => throw new InvalidOperationException();
        await task.Execute(this.context);
        task.OnExecuteTask = _ => throw new OperationCanceledException();
        await task.Execute(this.context);

        var results = await logic.GetTasks();
        Assert.Multiple(() =>
        {
            Assert.That(results.Select(t => t.State), Is.All.EqualTo(TaskState.Finished));
            Assert.That(results.Select(t => t.FinishedReason), Is.EqualTo(new[] { FinishedReason.Canceled, FinishedReason.Error, FinishedReason.Completed }));
        });
    }

    /// <summary>
    /// Tests Execute handles OperationCanceledException and logs warning.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Execute_HandlesOperationCanceledException()
    {
        // Setup
        this.testee.OnExecuteTask = _ => throw new OperationCanceledException();

        // Execute and Assert
        await Assert.DoesNotThrowAsync(async () => await this.testee.Execute(this.context));
        this.dataStore.Received().ClearData("TestGroup.UnitTestJob");
    }

    /// <summary>
    /// Tests Execute handles generic exception and logs error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Execute_HandlesGenericException()
    {
        // Setup
#pragma warning disable CA2201 // Do not raise reserved exception types
        this.testee.OnExecuteTask = _ => throw new Exception("Test error");
#pragma warning restore CA2201 // Do not raise reserved exception types

        // Execute and Assert
        await Assert.DoesNotThrowAsync(async () => await this.testee.Execute(this.context));
        this.logger.Received().LogError(Arg.Any<Exception>(), "Error during task execution");
        _ = this.notificationsLogic.Received(1).AddNotification(
            "TaskExecuteFailed",
            titleArgs: Arg.Any<object[]>(),
            messageArgs: Arg.Any<object[]>(),
            type: NotificationTypeDto.System,
            severity: NotificationSeverityDto.Medium,
            source: "Task Base");
        this.dataStore.Received().ClearData("TestGroup.UnitTestJob");
    }

    /// <summary>
    /// Tests Execute rethrows JobExecutionException.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Execute_RethrowsJobExecutionException()
    {
        // Setup
        this.testee.OnExecuteTask = _ => throw new JobExecutionException();

        // Execute and Assert
        await Assert.ThrowsAsync<JobExecutionException>(async () => await this.testee.Execute(this.context));
    }

    /// <summary>
    /// Tests JobKey returns correct job key string.
    /// </summary>
    [Test]
    public void JobKey_ReturnsCorrectKey()
    {
        // Execute
        var result = TaskBase.JobKey(this.context);

        // Assert
        Assert.That(result, Is.EqualTo("TestGroup.UnitTestJob"));
    }

    /// <summary>
    /// Tests CheckForInterrupt throws OperationCanceledException if token cancelled.
    /// </summary>
    [Test]
    public void CheckForInterrupt_ThrowsIfCancelled()
    {
        // Setup
        var cancelledContext = Substitute.For<IJobExecutionContext>();
        var jobKey = new JobKey("Test", "Test");
        var jobDetail = Substitute.For<IJobDetail>();
        jobDetail.Key.Returns(jobKey);
        cancelledContext.JobDetail.Returns(jobDetail);

        var cts = new CancellationTokenSource();
        cts.Cancel();
        cancelledContext.CancellationToken.Returns(cts.Token);

        // Execute and Assert
        Assert.Throws<OperationCanceledException>(() => this.testee.CheckForInterrupt(cancelledContext));
    }

    /// <summary>
    /// Tests JobKey and CheckForInterrupt throw ArgumentNullException if context is null.
    /// </summary>
    [Test]
    public void JobKey_ThrowsArgumentNullException_IfNull() => Assert.Throws<ArgumentNullException>(() => TaskBase.JobKey(null!));

    /// <summary>
    /// Tests Kill completes without error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Kill_DoesNothing() => await Assert.DoesNotThrowAsync(this.testee.Kill);

    /// <summary>
    /// Tests PreScheduleSteps and PostScheduleSteps do not throw if options are null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task PreAndPostScheduleSteps_DoNotThrowIfOptionsNull()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();
        var job = Substitute.For<IJobDetail>();

        // Execute and Assert
        await Assert.DoesNotThrowAsync(async () => await TaskBase.PreScheduleSteps(scheduler, job, null));
        await Assert.DoesNotThrowAsync(async () => await TaskBase.PostScheduleSteps(scheduler, job, null));
    }

    /// <summary>
    /// Tests InterruptAndWait completes if job is not running (already finished).
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InterruptAndWait_JobNotRunning_CompletesImmediately()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();
        var job = Substitute.For<IJobDetail>();
        var jobKey = new JobKey("JobA", "GroupA");
        job.Key.Returns(jobKey);

        scheduler.Interrupt(jobKey).Returns(false);
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(Runs());

        // Execute & Assert
        await Assert.DoesNotThrowAsync(async () => await TaskBase.InterruptAndWait(scheduler, job, 2));
    }

    /// <summary>
    /// Tests InterruptAndWait waits for job to finish within timeout.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InterruptAndWait_JobRunning_FinishesWithinTimeout()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();
        var job = Substitute.For<IJobDetail>();
        var jobKey = new JobKey("JobB", "GroupB");
        job.Key.Returns(jobKey);

        // first call: running, second call: finished
        scheduler.Interrupt(jobKey).Returns(false);
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(Runs(jobKey), Runs());

        // Execute & Assert
        await Assert.DoesNotThrowAsync(async () => await TaskBase.InterruptAndWait(scheduler, job, 2));
    }

    /// <summary>
    /// Tests InterruptAndWait calls Kill if job does not finish in time and JobInstance is TaskBase.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InterruptAndWait_JobDoesNotFinish_CallsKillOnTaskBase()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();
        var job = Substitute.For<IJobDetail>();
        var jobKey = new JobKey("JobC", "GroupC");
        job.Key.Returns(jobKey);

        var taskBase = Substitute.ForPartsOf<TaskBase>(
            Substitute.For<ITaskRuntimeDataStore>(),
            Substitute.For<ILogger<TaskBase>>(),
            Substitute.For<INotificationsLogic>());
        var context = Substitute.For<IJobExecutionContext>();
        context.JobDetail.Returns(job);
        context.JobInstance.Returns(taskBase);
        context.FireInstanceId.Returns(jobKey.ToString());

        // the task runs until the end of the test
        var finish = new TaskCompletionSource();
        taskBase.ExecuteTask(context).Returns(finish.Task);
        var execution = taskBase.Execute(context);

        // job never finishes
        scheduler.Interrupt(jobKey).Returns(false);
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(Runs(jobKey));

        // Run InterruptAndWait with a very short timeout so it triggers Kill
        await Assert.DoesNotThrowAsync(async () => await TaskBase.InterruptAndWait(scheduler, job, 1));

        // Assert Kill was called
        await taskBase.Received().Kill();

        finish.SetResult();
        await execution;
        Assert.That(TaskBase.GetRunningContext(context.FireInstanceId), Is.Null);
    }

    /// <summary>
    /// Tests InterruptAndWait does not throw if the job does not run in this process.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InterruptAndWait_JobDoesNotFinish_NoKillIfNotInThisProcess()
    {
        // Setup
        var scheduler = Substitute.For<IScheduler>();
        var job = Substitute.For<IJobDetail>();
        var jobKey = new JobKey("JobD", "GroupD");
        job.Key.Returns(jobKey);

        scheduler.Interrupt(jobKey).Returns(false);
        scheduler.QueryFireInstances(Arg.Any<FireInstanceQuery>()).Returns(Runs(jobKey));

        // Run InterruptAndWait with a short timeout
        await Assert.DoesNotThrowAsync(async () => await TaskBase.InterruptAndWait(scheduler, job, 1));
    }

    /// <summary>
    /// Tests InterruptAndWait throws ArgumentNullException if scheduler or job is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InterruptAndWait_ThrowsIfNullArgs()
    {
        // Assert
        var job = Substitute.For<IJobDetail>();
        await Assert.ThrowsAsync<NullReferenceException>(async () => await TaskBase.InterruptAndWait(null!, job, 1));

        var scheduler = Substitute.For<IScheduler>();
        await Assert.ThrowsAsync<NullReferenceException>(async () => await TaskBase.InterruptAndWait(scheduler, null!, 1));
    }

    private static PagedResult<FireInstance> Runs(params JobKey[] jobKeys) => new(
        jobKeys.Select(x => new FireInstance(x.ToString(), new TriggerKey(x.Name, x.Group), x, "node", FireInstanceState.Executing, DateTimeOffset.UtcNow, null, null)).ToList(),
        false,
        null);

    /// <summary>
    /// Dummy TaskBase implementation.
    /// </summary>
    private sealed class TestTaskBase(
        ITaskRuntimeDataStore dataStore,
        ILogger<TaskBase> logger,
        INotificationsLogic notifications) : TaskBase(dataStore, logger, notifications)
    {
#pragma warning disable SA1401 // Fields should be private
        public Func<IJobExecutionContext, Task> OnExecuteTask = _ => Task.CompletedTask;
#pragma warning restore SA1401 // Fields should be private

        public bool ExecuteTaskCalled { get; private set; }

        /// <inheritdoc />
        public override Task ExecuteTask(IJobExecutionContext context)
        {
            this.ExecuteTaskCalled = true;
            return this.OnExecuteTask(context);
        }

        /// <inheritdoc />
        public override Task Kill() => Task.CompletedTask;
    }
}
