// <copyright file="TaskBase.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Tasks;
using KapitelShelf.Api.Logic.Interfaces;
using Quartz;

[assembly: InternalsVisibleTo("KapitelShelf.Api.Tests")]

namespace KapitelShelf.Api.Tasks;

/// <summary>
/// The base class for all tasks to inherit from.
/// </summary>
public abstract class TaskBase(
    ITaskRuntimeDataStore dataStore,
    ILogger<TaskBase> logger,
    INotificationsLogic notifications) : IJob
{
#pragma warning disable SA1401 // Fields should be private
    internal readonly ILogger<TaskBase> Logger = logger;

    internal readonly ITaskRuntimeDataStore DataStore = dataStore;

    internal readonly INotificationsLogic Notifications = notifications;
#pragma warning restore SA1401 // Fields should be private

    // Quartz only lists the running jobs, but not their instances
    private static readonly ConcurrentDictionary<string, IJobExecutionContext> RunningContexts = new();

    /// <summary>Gets or sets a more specific name for a one-shot execution.</summary>
    protected string? FinishedTaskName { get; set; }

    /// <summary>Gets or sets details about the outcome shown in Finished Tasks.</summary>
    protected string? FinishedTaskDescription { get; set; }

    /// <summary>Gets or sets a value indicating whether to show this run in Finished Tasks.</summary>
    protected bool IncludeInHistory { get; set; } = true;

    /// <summary>Gets or sets the outcome shown for a one-shot execution.</summary>
    protected FinishedReason Outcome { get; set; }

    /// <inheritdoc/>
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        this.Outcome = FinishedReason.Completed;
        RunningContexts[context.FireInstanceId] = context;
        try
        {
            this.DataStore.SetProgress(JobKey(context), 0);

            cancellationToken.ThrowIfCancellationRequested();
            await this.ExecuteTask(context);
        }
        catch (JobExecutionException)
        {
            this.Outcome = FinishedReason.Error;
            throw;
        }
        catch (OperationCanceledException)
        {
            this.Outcome = FinishedReason.Canceled;
            this.Logger.LogWarning("Task '{JobKey}' was canceled", context?.JobDetail.Key.ToString());
        }
        catch (Exception ex)
        {
            this.Outcome = FinishedReason.Error;
            _ = this.Notifications.AddNotification(
                    "TaskExecuteFailed",
                    titleArgs: [context.JobDetail.Key],
                    messageArgs: [context.JobDetail.Description ?? "-", ex.Message],
                    type: NotificationTypeDto.System,
                    severity: NotificationSeverityDto.Medium,
                    source: "Task Base");

            this.Logger.LogError(ex, "Error during task execution");
        }
        finally
        {
            RunningContexts.TryRemove(context.FireInstanceId, out _);
            this.DataStore.ClearData(JobKey(context));

            // Keep one-shot runs in Finished Tasks after Quartz removes their triggers.
            if (this.IncludeInHistory && context.Trigger is ISimpleTrigger { RepeatCount: 0 })
            {
                var job = context.JobDetail;
                this.DataStore.AddFinishedTask(new TaskDTO
                {
                    Name = this.FinishedTaskName ?? job.Key.Name,
                    TriggerName = context.Trigger.Key.Name,
                    Category = job.Key.Group,
                    Description = this.FinishedTaskDescription ?? job.Description,
                    IsSingleExecution = true,
                    State = TaskState.Finished,
                    FinishedReason = this.Outcome,
                    LastExecution = DateTimeOffset.UtcNow,
                });
            }
        }
    }

    /// <summary>
    /// The execute method for the task.
    /// </summary>
    /// <param name="context">The task context.</param>
    /// <returns>A task.</returns>
    public abstract Task ExecuteTask(IJobExecutionContext context);

    /// <summary>
    /// Kill the task.
    /// </summary>
    /// <returns>A task.</returns>
    public abstract Task Kill();

    /// <summary>
    /// Get the job key for a task.
    /// </summary>
    /// <param name="context">The job context.</param>
    /// <returns>The job key.</returns>
    public static string JobKey(IJobExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.JobDetail.Key.ToString();
    }

    /// <summary>
    /// Check if the scheduler interrupted this job.
    /// </summary>
    /// <param name="context">The context.</param>
    public void CheckForInterrupt(IJobExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.CancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>
    /// Steps to run pre-schedule.
    /// </summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="job">The job.</param>
    /// <param name="options">The task schedule options.</param>
    /// <returns>A task.</returns>
    public static async Task PreScheduleSteps(IScheduler scheduler, IJobDetail job, TaskScheduleOptionsDTO? options)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(job);

        if (options is null)
        {
            return;
        }

        if (options.StopTaskIfRunning)
        {
            await InterruptAndWait(scheduler, job, timeout: 30);
        }

        if (options.WaitForFinish)
        {
            WaitForTaskListener listener = new(job.Key.ToString());
            scheduler.ListenerManager.AddJobListener(listener);
        }
    }

    /// <summary>
    /// Steps to run post-schedule.
    /// </summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="job">The job.</param>
    /// <param name="options">The task schedule options.</param>
    /// <returns>A task.</returns>
    public static async Task PostScheduleSteps(IScheduler scheduler, IJobDetail job, TaskScheduleOptionsDTO? options)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(job);

        if (options is null)
        {
            return;
        }

        if (options.WaitForFinish)
        {
            var listener = scheduler.ListenerManager.GetJobListener(WaitForTaskListener.PublicName);
            if (listener is not null)
            {
                await ((WaitForTaskListener)listener).WaitAsync(60);
            }
        }
    }

    /// <summary>
    /// Get the context of a job that is running in this process.
    /// </summary>
    /// <param name="fireInstanceId">The id of the run.</param>
    /// <returns>The context, or null if the job is not running.</returns>
    internal static IJobExecutionContext? GetRunningContext(string fireInstanceId) => RunningContexts.GetValueOrDefault(fireInstanceId);

    /// <summary>
    /// Interrupt a job and wait for it to finish.
    /// </summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="job">The job.</param>
    /// <param name="timeout">The timeout.</param>
    /// <returns>A task.</returns>
    internal static async Task InterruptAndWait(IScheduler scheduler, IJobDetail job, int timeout = 30)
    {
        var logger = LoggerFactory.Create(x => x.AddConsole()).CreateLogger<TaskBase>();

        // Request job interruption
        await scheduler.Interrupt(job.Key);

        var sw = Stopwatch.StartNew();
        bool finished = false;
        FireInstance? running = null;

        // Poll every 500ms for up to the timeout
        while (sw.Elapsed.TotalSeconds < timeout)
        {
            var runs = (await scheduler.QueryFireInstances(new FireInstanceQuery { Job = job.Key })).Items;
            running = runs.Count > 0 ? runs[0] : null;

            if (running == null)
            {
                finished = true;
                break; // job has finished
            }

            await Task.Delay(500);
        }

        // If still running after timeout, try to call Kill
        if (!finished && running != null)
        {
            if (GetRunningContext(running.FireInstanceId)?.JobInstance is TaskBase taskInstance)
            {
                logger.LogWarning("Killing job with key '{JobKey}'", job.Key.ToString());
                await taskInstance.Kill();
            }
            else
            {
                logger.LogError("Job with key '{JobKey}' could not be killed", job.Key.ToString());
            }
        }
    }
}
