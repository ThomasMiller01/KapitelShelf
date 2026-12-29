// <copyright file="UpdateWatchlists.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Tasks;
using KapitelShelf.Api.DTOs.Watchlist;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace KapitelShelf.Api.Tasks.Watchlist;

/// <summary>
/// Runs manual and automatic watchlist refreshes through one Quartz job.
/// </summary>
[DisallowConcurrentExecution]
public class UpdateWatchlists(
    ITaskRuntimeDataStore dataStore,
    ILogger<TaskBase> logger,
    INotificationsLogic notifications,
    IDynamicSettingsManager settings,
    IWatchlistLogic logic,
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory) : TaskBase(dataStore, logger, notifications)
{
    private readonly IWatchlistLogic logic = logic;

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    /// <summary>
    /// Sets the series for an initial check after it is added to the watchlist.
    /// </summary>
    public Guid? SeriesId { private get; set; }

    internal static JobKey Key { get; } = new("Update Watchlists", "Watchlist");

    internal static TriggerKey AutomaticTrigger { get; } = new(Key.Name, Key.Group);

    internal static TriggerKey ManualTrigger { get; } = new("Update now", Key.Group);

    /// <inheritdoc/>
    public override async Task ExecuteTask(IJobExecutionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var automatic = context.Trigger.Key.Equals(AutomaticTrigger);
        if (automatic)
        {
            this.FinishedTaskName = "Automatic watchlist update";
        }

        try
        {
            await this.Refresh(context);
        }
        finally
        {
            // Only the automatic trigger owns the next check, even when this run fails or is skipped.
            if (automatic)
            {
                await Schedule(context.Scheduler);
                this.IncludeInHistory = this.Outcome != FinishedReason.Skipped;
            }
        }
    }

    /// <inheritdoc/>
    public override Task Kill() => Task.CompletedTask;

    /// <summary>Schedule regular batches of due series or an immediate check of one series.</summary>
    internal static async Task Schedule(
        IScheduler scheduler,
        TaskScheduleOptionsDTO? options = null,
        Guid? seriesId = null,
        CancellationToken cancellationToken = default)
    {
        var internalTask = new InternalTask<UpdateWatchlists>
        {
            Title = Key.Name,
            Category = Key.Group,
            Description = "Searches for new volumes of the watched series.",
        };

        var job = internalTask.JobDetail
            .StoreDurably()
            .Build();

        await PreScheduleSteps(scheduler, job, options);

        if (seriesId.HasValue)
        {
            // Keep the series ID on the one-shot trigger so it does not affect the recurring job.
            var trigger = TriggerBuilder.Create()
                .ForJob(Key)
                .UsingJobData(nameof(SeriesId), seriesId.Value.ToString())
                .StartNow()
                .Build();

            await scheduler.ScheduleJob(trigger, cancellationToken: cancellationToken);
        }
        else
        {
            var delay = TimeSpan.FromSeconds(Random.Shared.Next(15 * 60, (45 * 60) + 1));
            var trigger = internalTask.Trigger
                .ForJob(Key)
                .StartAt(DateTimeOffset.UtcNow.Add(delay))
                .Build();

            await scheduler.ScheduleJob(job, [trigger], ScheduleJobOptions.Replacing, cancellationToken);
        }

        await PostScheduleSteps(scheduler, job, options);
    }

    private static Task<List<Guid>> GetSeriesIds(
        KapitelShelfDBContext context, Guid? seriesId, bool manual, CancellationToken token)
    {
        var watchlists = context.Watchlist.AsQueryable();
        if (seriesId.HasValue)
        {
            watchlists = watchlists.Where(w => w.SeriesId == seriesId);
        }

        // All users watching a series share its results.
        var cutoff = manual ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddDays(-1);
        var due = watchlists
            .GroupBy(w => w.SeriesId)
            .Select(group => new { SeriesId = group.Key, LastChecked = group.Max(w => w.LastChecked) })
            .Where(series => series.LastChecked <= cutoff)
            .OrderBy(series => series.LastChecked)
            .ThenBy(series => series.SeriesId)
            .Select(series => series.SeriesId);

        if (!manual && !seriesId.HasValue)
        {
            due = due.Take(2);
        }

        return due.ToListAsync(token);
    }

    private async Task Refresh(IJobExecutionContext context)
    {
        if (this.SeriesId.HasValue)
        {
            this.FinishedTaskName = "Check added series";
        }

        var automaticUpdatesEnabled = await settings.GetAsync<bool>(StaticConstants.DynamicSettingWatchlistAutomaticUpdates);
        var manual = context.Trigger.Key.Equals(ManualTrigger);
        if (!manual && !automaticUpdatesEnabled.Value)
        {
            // automatic updates are disabled, so this task can only be triggered manually
            this.IncludeInHistory = false;
            this.Outcome = FinishedReason.Skipped;
            return;
        }

        var token = context.CancellationToken;
        await using var dbContext = await this.dbContextFactory.CreateDbContextAsync(token);

        var ids = await GetSeriesIds(dbContext, this.SeriesId, manual, token);
        if (ids.Count == 0)
        {
            this.Outcome = FinishedReason.Skipped;
            return;
        }

        // Carry only active provider cooldowns into the next run.
        var issues = this.logic.ProviderIssues;
        issues.RemoveAll(issue => issue.RetryAt is null || issue.RetryAt <= DateTimeOffset.UtcNow);
        var jobKey = JobKey(context);
        var checkedCount = 0;

        void ReportProgress(int percentage)
        {
            this.DataStore.SetProgress(jobKey, checkedCount, ids.Count, percentage);
        }

        foreach (var id in ids)
        {
            token.ThrowIfCancellationRequested();
            WatchlistProviderIssueDTO? issue;
            try
            {
                issue = await logic.UpdateWatchlist(id, issues, ReportProgress, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                this.Logger.LogError(ex, "Unable to update watched series {SeriesId}", id);
                issue = WatchlistProviderIssueDTO.Failed("Watchlist", ex);
            }

            if (issue is not null && !issues.Contains(issue))
            {
                issues.Add(issue);
            }

            ReportProgress(100);
            checkedCount++;
        }

        token.ThrowIfCancellationRequested();
        if (issues.Count > 0)
        {
            this.Outcome = issues.Any(issue => issue.Outcome == "failed") ? FinishedReason.Error : FinishedReason.Deferred;
            this.FinishedTaskDescription = string.Join(" ", issues.Select(issue => issue.RetryAt is { } retry
                ? $"{issue.Provider} deferred. Retry: {{{{datetime:{retry.UtcDateTime:s}Z}}}}."
                : $"{issue.Provider} failed. {issue.Reason}".TrimEnd()));
        }
    }
}
