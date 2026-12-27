// <copyright file="FailedCloudFileImportDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;

namespace KapitelShelf.Api.DTOs.CloudStorage;

/// <summary>
/// The failed cloud file import dto.
/// </summary>
public class FailedCloudFileImportDTO
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the file name.
    /// </summary>
    public string FileName { get; set; } = null!;

    /// <summary>
    /// Gets or sets the folder inside the cloud directory.
    /// </summary>
    public string Folder { get; set; } = null!;

    /// <summary>
    /// Gets or sets the file size in bytes.
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the import error message.
    /// </summary>
    public string ErrorMessage { get; set; } = null!;

    /// <summary>
    /// Gets or sets the reason why the import failed.
    /// </summary>
    public ImportErrorReasonDTO Reason { get; set; }

    /// <summary>
    /// Gets or sets the date of the last failed import.
    /// </summary>
    public DateTime FailedAt { get; set; }
}
