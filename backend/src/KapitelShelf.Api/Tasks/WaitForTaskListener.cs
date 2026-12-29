// <copyright file="WaitForTaskListener.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using Quartz;

namespace KapitelShelf.Api.Tasks;

/// <summary>
/// Wait for a task to finish listener.
/// </summary>
public class WaitForTaskListener(string jobKey) : IJobListener
{
    private readonly string jobKey = jobKey;

    private readonly TaskCompletionSource<bool> task = new();

    /// <summary>
    /// Gets the public name.
    /// </summary>
    public static string PublicName => "WaitForTaskListener";

    /// <inheritdoc/>
    public string Name => PublicName;

    /// <inheritdoc/>
    public ValueTask JobToBeExecuted(IJobExecutionContext context, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    /// <inheritdoc/>
    public ValueTask JobExecutionVetoed(IJobExecutionContext context, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    /// <inheritdoc/>
    public ValueTask JobWasExecuted(IJobExecutionContext context, JobExecutionException? jobException, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.JobDetail.Key.ToString() == this.jobKey)
        {
            this.task.TrySetResult(jobException == null);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Wait for the task to finish.
    /// </summary>
    /// <param name="timeout">Stop waiting after timeout in seconds.</param>
    /// <returns>True if task succeeded, otherwise false.</returns>
    public Task<bool> WaitAsync(int timeout = 60) => this.task.Task.WaitAsync(new CancellationTokenSource(timeout * 1000).Token);
}
