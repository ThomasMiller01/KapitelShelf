// <copyright file="FailedCloudFileImportModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models.CloudStorage;

/// <summary>
/// The failed cloud file import model.
/// </summary>
public class FailedCloudFileImportModel
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the file info id..
    /// </summary>
    public Guid FileInfoId { get; set; }

    /// <summary>
    /// Gets or sets the file info.
    /// </summary>
    public FileInfoModel FileInfo { get; set; } = null!;

    /// <summary>
    /// Gets or sets the storage id.
    /// </summary>
    public Guid StorageId { get; set; }

    /// <summary>
    /// Gets or sets the storage.
    /// </summary>
    public CloudStorageModel Storage { get; set; } = null!;

    /// <summary>
    /// Gets or sets the import error message.
    /// </summary>
    public string ErrorMessaget { get; set; } = null!;

    /// <summary>
    /// Gets or sets the reason why the import failed.
    /// </summary>
    public ImportErrorReason Reason { get; set; }

    /// <summary>
    /// Gets or sets the date of the last failed import.
    /// </summary>
    public DateTime FailedAt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user ignores this file.
    /// Ignored files are hidden and not imported by scans, until they are retried or changed.
    /// </summary>
    public bool IsIgnored { get; set; }
}
