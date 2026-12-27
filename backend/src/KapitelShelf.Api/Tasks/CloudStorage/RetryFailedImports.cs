// <copyright file="RetryFailedImports.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.Tasks;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.CloudStorages;
using Quartz;

namespace KapitelShelf.Api.Tasks.CloudStorage;

/// <summary>
/// Retry the failed imports of a cloud storage.
/// </summary>
public class RetryFailedImports(
    ITaskRuntimeDataStore dataStore,
    ILogger<TaskBase> logger,
    INotificationsLogic notifications,
    ICloudStoragesLogic logic) : TaskBase(dataStore, logger, notifications)
{
    private readonly ICloudStoragesLogic logic = logic;

    /// <summary>
    /// Sets the storage id.
    /// </summary>
    public Guid StorageId { private get; set; }

    /// <summary>
    /// Sets the comma separated ids of the failed imports.
    /// </summary>
    public string FailedImportIds { private get; set; } = string.Empty;

    /// <summary>
    /// Sets what to do when a book already exists with another file.
    /// </summary>
    public string DuplicateHandling { private get; set; } = nameof(DuplicateHandlingDTO.KeepExisting);

    /// <inheritdoc/>
    public override async Task ExecuteTask(IJobExecutionContext context)
    {
        var storage = await this.logic.GetStorage(this.StorageId);
        if (storage is null)
        {
            // storage deleted
            return;
        }

        var failedImportIds = this.FailedImportIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(Guid.Parse)
            .ToList();

        // check for interrupts and update task progress
        void OnFileRetried(int totalFiles, int fileIndex)
        {
            this.CheckForInterrupt(context);
            this.DataStore.SetProgress(JobKey(context), fileIndex, totalFiles);
        }

        await this.logic.RetryFailedImports(storage, failedImportIds, onFileRetried: OnFileRetried, duplicateHandling: Enum.Parse<DuplicateHandlingDTO>(this.DuplicateHandling));
    }

    /// <summary>
    /// Schedule this task.
    /// </summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="storage">The storage.</param>
    /// <param name="failedImportIds">The ids of the failed imports.</param>
    /// <param name="duplicateHandling">What to do when the book already exists with another file.</param>
    /// <param name="options">The task schedule options.</param>
    /// <returns>The job key.</returns>
    public static async Task<string> Schedule(IScheduler scheduler, CloudStorageDTO storage, List<Guid> failedImportIds, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting, TaskScheduleOptionsDTO? options = null)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(failedImportIds);

        var internalTask = new InternalTask<RetryFailedImports>
        {
            // unique title, so another retry does not replace one that is still waiting
            Title = $"Retry Failed Imports of {storage.Type} [{Guid.NewGuid().ToString()[..8]}]",
            Category = "Cloud Storage",
            Description = $"Import {failedImportIds.Count} failed file(s) of '{storage.CloudDirectory}' again",
            StartNow = true,
        };

        var job = internalTask.JobDetail
            .UsingJobData(nameof(StorageId), storage.Id.ToString())
            .UsingJobData(nameof(FailedImportIds), string.Join(',', failedImportIds))
            .UsingJobData(nameof(DuplicateHandling), duplicateHandling.ToString())
            .Build();

        var trigger = internalTask.Trigger
            .Build();

        await PreScheduleSteps(scheduler, job, options);

        await scheduler.ScheduleJob(job, trigger);

        await PostScheduleSteps(scheduler, job, options);

        return job.Key.ToString();
    }

    /// <inheritdoc/>
    public override async Task Kill() => await Task.CompletedTask;
}
