// <copyright file="ICloudStoragesLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Diagnostics;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Data.Models.CloudStorage;

namespace KapitelShelf.Api.Logic.Interfaces.CloudStorages;

/// <summary>
/// The interface for the cloud storages logic.
/// </summary>
public interface ICloudStoragesLogic
{
    /// <summary>
    /// Check if the cloud is configured.
    /// </summary>
    /// <param name="cloudType">The cloud type.</param>
    /// <returns>True if the cloud is configured, otherwise false.</returns>
    Task<bool> IsConfigured(CloudTypeDTO cloudType);

    /// <summary>
    /// Configure the the cloud.
    /// </summary>
    /// <param name="cloudType">The cloud type.</param>
    /// <param name="configureCloudDto">The configure cloud dto.</param>
    /// <returns>A task.</returns>
    Task Configure(CloudTypeDTO cloudType, ConfigureCloudDTO configureCloudDto);

    /// <summary>
    /// Configure the the cloud directory.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="directory">The cloud directory.</param>
    /// <returns>A task.</returns>
    Task ConfigureDirectory(Guid storageId, string directory);

    /// <summary>
    /// Set the profiles whose libraries receive the books of a storage. Only affects books that are imported afterwards.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="userIds">The profile ids, at least one.</param>
    /// <returns>A task.</returns>
    Task SetProfiles(Guid storageId, List<Guid> userIds);

    /// <summary>
    /// Get the cloud configuration.
    /// </summary>
    /// <param name="cloudType">The cloud type.</param>
    /// <returns>The cloud configuration.</returns>
    Task<CloudConfigurationDTO> GetConfiguration(CloudTypeDTO cloudType);

    /// <summary>
    /// Get the cloud storage.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>The storage model.</returns>
    Task<CloudStorageModel?> GetStorageModel(Guid storageId);

    /// <summary>
    /// Get all storages that are downloaded.
    /// </summary>
    /// <returns>The storage models.</returns>
    Task<List<CloudStorageModel>> GetDownloadedStorageModels();

    /// <summary>
    /// Get the cloud storage.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>The storage dto.</returns>
    Task<CloudStorageDTO?> GetStorage(Guid storageId);

    /// <summary>
    /// Mark the storage as downloaded.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>A task.</returns>
    Task MarkStorageAsDownloaded(Guid storageId);

    /// <summary>
    /// List all the cloud storages.
    /// </summary>
    /// <param name="cloudType">The cloud type.</param>
    /// <returns>The cloud storages.</returns>
    Task<List<CloudStorageDTO>> ListCloudStorages(CloudTypeDTO cloudType);

    /// <summary>
    /// List all the cloud storages.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="path">The start path of the directories to list.</param>
    /// <returns>The cloud storages.</returns>
    Task<List<CloudStorageDirectoryDTO>> ListCloudStorageDirectories(Guid storageId, string path);

    /// <summary>
    /// Delete a cloud storage.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>The cloud storages.</returns>
    Task<CloudStorageDTO?> DeleteCloudStorage(Guid storageId);

    /// <summary>
    /// Add a fail to import a cloud file.
    /// </summary>
    /// <param name="storage">The cloud storage.</param>
    /// <param name="fileInfo">The file info.</param>
    /// <param name="errorMessage">The error message.</param>
    /// <param name="reason">The reason why the import failed.</param>
    /// <param name="isIgnored">Hide the file from the failed imports.</param>
    /// <returns>A task.</returns>
    Task AddCloudFileImportFail(CloudStorageDTO storage, FileInfoDTO fileInfo, string errorMessage, ImportErrorReasonDTO reason = ImportErrorReasonDTO.Other, bool isIgnored = false);

    /// <summary>
    /// Check if the import for this storage and file failed before.
    /// </summary>
    /// <param name="storage">The cloud storage.</param>
    /// <param name="file">The file.</param>
    /// <returns>True if the import failed before, otherwise false.</returns>
    Task<bool> CloudFileImportFailed(CloudStorageDTO storage, IFormFile file);

    /// <summary>
    /// Get the files of a storage that could not be imported, newest first.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="page">The page number.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="ignored">Get only the ignored files, instead of the files that are not ignored.</param>
    /// <param name="filter">Get only the files whose folder, name or error contain all of these words.</param>
    /// <returns>The failed imports, or null if the storage does not exist.</returns>
    Task<PagedResult<FailedCloudFileImportDTO>?> GetFailedImports(Guid storageId, int page, int pageSize, bool ignored = false, string? filter = null);

    /// <summary>
    /// Ignore failed imports, so they are hidden and not imported by scans.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="failedImportIds">The ids of the failed imports.</param>
    /// <returns>A task.</returns>
    Task IgnoreFailedImports(Guid storageId, List<Guid> failedImportIds);

    /// <summary>
    /// Import files again that could not be imported before.
    /// </summary>
    /// <param name="storage">The cloud storage.</param>
    /// <param name="failedImportIds">The ids of the failed imports.</param>
    /// <param name="onFileRetried">Called after each file was retried with: (totalFiles, fileIndex).</param>
    /// <param name="duplicateHandling">What to do when the book already exists with another file.</param>
    /// <returns>A task.</returns>
    /// <remarks>This method is possibly long running.</remarks>
    Task RetryFailedImports(CloudStorageDTO storage, List<Guid> failedImportIds, Action<int, int>? onFileRetried = null, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting);

    /// <summary>
    /// Retry failed imports task. Ignored files are not ignored anymore.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <param name="failedImportIds">The ids of the failed imports.</param>
    /// <param name="duplicateHandling">What to do when the book already exists with another file.</param>
    /// <returns>A task.</returns>
    Task RetryFailedImportsTask(Guid storageId, List<Guid> failedImportIds, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting);

    /// <summary>
    /// Sync a single storage.
    /// </summary>
    /// <param name="storage">The storage to sync.</param>
    /// <param name="onOutput">Called when output gets written to.</param>
    /// <param name="onProcessStarted">Called when the process got started.</param>
    /// <param name="cancellationToken">The cancelation token.</param>
    /// <returns>A task.</returns>
    /// <remarks>This method is possibly long running.</remarks>
    Task SyncStorage(CloudStorageDTO storage, Action<string>? onOutput = null, Action<Process>? onProcessStarted = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete the data of a storage.
    /// </summary>
    /// <param name="storage">The storage whose data to delete.</param>
    /// <param name="removeOnlyCloudData">Only delete the cloud data or everything including the config.</param>
    /// <param name="onFileDelete">Called after a file was deleted with: (filepath, totalFiles, fileIndex).</param>
    /// <remarks>This method is possibly long running.</remarks>
    void DeleteStorageData(CloudStorageDTO storage, bool removeOnlyCloudData = false, Action<string, int, int>? onFileDelete = null);

    /// <summary>
    /// Sync a single cloud storage task.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>A task.</returns>
    Task SyncSingleStorageTask(Guid storageId);

    /// <summary>
    /// Scan the cloud storages for new books to import.
    /// </summary>
    /// <param name="storage">The cloud storage.</param>
    /// <param name="onFileScanned">Called after each file was scanned with: (totalFiles, fileIndex).</param>
    /// <returns>A task.</returns>
    Task ScanStorageForBooks(CloudStorageDTO storage, Action<int, int>? onFileScanned = null);

    /// <summary>
    /// Scan a single cloud storage for new books to import task.
    /// </summary>
    /// <param name="storageId">The storage id.</param>
    /// <returns>A task.</returns>
    Task ScanSingleStorageTask(Guid storageId);

    /// <summary>
    /// Initally download the storage data, if it is not present on disk yet.
    /// </summary>
    /// <param name="storage">The storage to download.</param>
    /// <param name="onOutput">Called when output gets written to.</param>
    /// <param name="onProcessStarted">Called when the process got started.</param>
    /// <param name="cancellationToken">The cancelation token.</param>
    /// <returns>A task.</returns>
    Task DownloadStorageInitially(CloudStorageDTO storage, Action<string>? onOutput = null, Action<Process>? onProcessStarted = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clean the storage directory if it exists.
    /// </summary>
    /// <param name="storage">The storage.</param>
    /// <returns>A task.</returns>
    Task CleanStorageDirectory(CloudStorageDTO storage);
}
