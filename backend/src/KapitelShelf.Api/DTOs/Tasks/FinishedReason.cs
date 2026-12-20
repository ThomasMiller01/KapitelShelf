// <copyright file="FinishedReason.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Tasks;

/// <summary>
/// The reason for the finished state of the task.
/// </summary>
public enum FinishedReason
{
    /// <summary>
    /// The task completed successfully.
    /// </summary>
    Completed = 0,

    /// <summary>
    /// The task run into an error and could not be re-scheduled.
    /// </summary>
    Error = 1,

    /// <summary>The task was canceled.</summary>
    Canceled = 2,

    /// <summary>The task was deferred.</summary>
    Deferred = 3,

    /// <summary>The task had no work to perform.</summary>
    Skipped = 4,
}
