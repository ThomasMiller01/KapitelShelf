// <copyright file="CloudStoragesLogic.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Text.Json;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.CloudStorage.RClone;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.DTOs.Tasks;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.CloudStorages;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Api.Settings;
using KapitelShelf.Api.Tasks.CloudStorage;
using KapitelShelf.Api.Utils;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.CloudStorage;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace KapitelShelf.Api.Logic.CloudStorages;

/// <summary>
/// The cloud storages base logic.
/// </summary>
public class CloudStoragesLogic(
    IDbContextFactory<KapitelShelfDBContext> dbContextFactory,
    Mapper mapper,
    KapitelShelfSettings settings,
    ISchedulerFactory schedulerFactory,
    IProcessUtils processUtils,
    ICloudStorage storage,
    ILogger<CloudStoragesLogic> logger,
    IBookParserManager bookParserManager,
    IBooksLogic booksLogic,
    IDynamicSettingsManager dynamicSettings,
    INotificationsLogic notifications) : ICloudStoragesLogic
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> ImportLocks = new();

    private readonly IDbContextFactory<KapitelShelfDBContext> dbContextFactory = dbContextFactory;

    private readonly Mapper mapper = mapper;

    private readonly KapitelShelfSettings settings = settings;

    private readonly ISchedulerFactory schedulerFactory = schedulerFactory;

    private readonly IProcessUtils processUtils = processUtils;

    private readonly ICloudStorage storage = storage;

    private readonly ILogger<CloudStoragesLogic> logger = logger;

    private readonly IBookParserManager bookParserManager = bookParserManager;

    private readonly IBooksLogic booksLogic = booksLogic;

    private readonly IDynamicSettingsManager dynamicSettings = dynamicSettings;

    private readonly INotificationsLogic notifications = notifications;

    /// <inheritdoc/>
    public async Task<bool> IsConfigured(CloudTypeDTO cloudType)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.CloudConfiguration
            .Where(x => x.Type == this.mapper.CloudTypeDtoToCloudType(cloudType))
            .AnyAsync();
    }

    /// <inheritdoc/>
    public async Task Configure(CloudTypeDTO cloudType, ConfigureCloudDTO configureCloudDto)
    {
        ArgumentNullException.ThrowIfNull(configureCloudDto);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var isConfigured = await this.IsConfigured(cloudType);
        if (isConfigured)
        {
            // update the current configuration
            var configuration = await context.CloudConfiguration
                .FirstOrDefaultAsync(x => x.Type == this.mapper.CloudTypeDtoToCloudType(cloudType));

            ArgumentNullException.ThrowIfNull(configuration);

            configuration.OAuthClientId = configureCloudDto.OAuthClientId;
        }
        else
        {
            // create a new configuration
            var configuration = new CloudConfigurationModel
            {
                Type = this.mapper.CloudTypeDtoToCloudType(cloudType),
                OAuthClientId = configureCloudDto.OAuthClientId,
            };
            context.CloudConfiguration.Add(configuration);
        }

        // invalidate all cloud storages and require re-authentication
        await context.CloudStorages
            .Where(x => x.Type == this.mapper.CloudTypeDtoToCloudType(cloudType))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.NeedsReAuthentication, true));

        await context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task ConfigureDirectory(Guid storageId, string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        // update the current configuration
        var storage = await context.CloudStorages
            .FirstOrDefaultAsync(x => x.Id == storageId);

        if (storage is null)
        {
            throw new InvalidOperationException(StaticConstants.CloudStorageStorageNotFoundExceptionKey);
        }

        storage.CloudDirectory = directory;
        storage.IsDownloaded = false;
        await context.SaveChangesAsync();

        // start initial download of the cloud directory
        var scheduler = await this.schedulerFactory.GetScheduler();

        // fire and forget task to get early response to frontend
        _ = InitialStorageDownload.Schedule(scheduler, this.mapper.CloudStorageModelToCloudStorageDto(storage), options: TaskScheduleOptionsDTO.RestartPreset);
    }

    /// <inheritdoc/>
    public async Task<CloudConfigurationDTO> GetConfiguration(CloudTypeDTO cloudType)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.CloudConfiguration
                .Where(x => x.Type == this.mapper.CloudTypeDtoToCloudType(cloudType))
                .Select(x => this.mapper.CloudConfigurationModelToCloudConfigurationDto(x))
                .FirstAsync();
    }

    /// <inheritdoc/>
    public async Task<CloudStorageModel?> GetStorageModel(Guid storageId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.CloudStorages
                .Where(x => x.Id == storageId)
                .FirstOrDefaultAsync();
    }

    /// <inheritdoc/>
    public async Task<List<CloudStorageModel>> GetDownloadedStorageModels()
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.CloudStorages
                .Where(x => x.IsDownloaded)
                .ToListAsync();
    }

    /// <inheritdoc/>
    public async Task<CloudStorageDTO?> GetStorage(Guid storageId)
    {
        var storageModel = await this.GetStorageModel(storageId);
        if (storageModel is null)
        {
            return null;
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var storage = this.mapper.CloudStorageModelToCloudStorageDto(storageModel);
        storage.FailedImportsCount = await context.FailedCloudFileImports
            .CountAsync(x => x.StorageId == storageId && !x.IsIgnored);
        storage.Profiles = await context.CloudStorageProfiles
            .Where(x => x.StorageId == storageId)
            .OrderBy(x => x.User.Username)
            .Select(x => this.mapper.UserModelToUserDto(x.User))
            .ToListAsync();

        return storage;
    }

    /// <inheritdoc/>
    public async Task SetProfiles(Guid storageId, List<Guid> userIds)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var profileIds = await context.Profiles
            .Where(x => userIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync();
        if (profileIds.Count == 0)
        {
            throw new ArgumentException("Select at least one profile.");
        }

        if (!await context.CloudStorages.AnyAsync(x => x.Id == storageId))
        {
            throw new InvalidOperationException(StaticConstants.CloudStorageStorageNotFoundExceptionKey);
        }

        var current = await context.CloudStorageProfiles
            .Where(x => x.StorageId == storageId)
            .ToListAsync();

        context.CloudStorageProfiles.RemoveRange(current.Where(x => !profileIds.Contains(x.UserId)));
        context.CloudStorageProfiles.AddRange(profileIds
            .Where(id => current.All(x => x.UserId != id))
            .Select(id => new CloudStorageProfileModel { StorageId = storageId, UserId = id }));
        await context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task MarkStorageAsDownloaded(Guid storageId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var storage = await context.CloudStorages
                .Where(x => x.Id == storageId)
                .FirstOrDefaultAsync();

        if (storage is null)
        {
            return;
        }

        storage.IsDownloaded = true;

        await context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task<List<CloudStorageDTO>> ListCloudStorages(CloudTypeDTO cloudType)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var storages = context.CloudStorages
            .Where(x => x.Type == this.mapper.CloudTypeDtoToCloudType(cloudType))
            .Select(this.mapper.CloudStorageModelToCloudStorageDto)
            .ToList();

        var failedImportsCounts = await context.FailedCloudFileImports
            .Where(x => !x.IsIgnored)
            .GroupBy(x => x.StorageId)
            .Select(x => new { StorageId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.StorageId, x => x.Count);

        var profiles = (await context.CloudStorageProfiles
            .OrderBy(x => x.User.Username)
            .Select(x => new { x.StorageId, x.User })
            .ToListAsync())
            .ToLookup(x => x.StorageId, x => this.mapper.UserModelToUserDto(x.User));

        foreach (var storage in storages)
        {
            storage.FailedImportsCount = failedImportsCounts.GetValueOrDefault(storage.Id);
            storage.Profiles = profiles[storage.Id].ToList();
        }

        return storages;
    }

    /// <inheritdoc/>
    public async Task<List<CloudStorageDirectoryDTO>> ListCloudStorageDirectories(Guid storageId, string path)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var cloudStorage = await context.CloudStorages
            .Where(x => x.Id == storageId)
            .FirstOrDefaultAsync();

        if (cloudStorage is null)
        {
            return [];
        }

        try
        {
            var output = await cloudStorage.ExecuteRCloneCommand(
                this.settings.CloudStorage.RClone,
                [
                    "lsjson",
                    $"\"{StaticConstants.CloudStorageRCloneConfigName}:{path}\"",
                    "--dirs-only",
                    "--fast-list",
                ],
                this.processUtils);

            var entries = JsonSerializer.Deserialize<List<RCloneListJsonDTO>>(output);
            ArgumentNullException.ThrowIfNull(entries);

            var directories = entries
                .Where(x => x.IsDir)
                .Select(this.mapper.RCloneListJsonDtoToCloudStorageDirectoryDto)
                .ToList();

            return directories;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("directory not found"))
        {
            _ = this.notifications.AddNotification(
                    "CloudStorageListDirectoriesDirectoryNotFound",
                    titleArgs: [$"{cloudStorage.Type}-{cloudStorage.CloudOwnerName}"],
                    messageArgs: [path, ex.Message],
                    type: NotificationTypeDto.Warning,
                    severity: NotificationSeverityDto.Medium,
                    source: "Cloud Storage");

            throw new InvalidOperationException(StaticConstants.CloudStorageDirectoryNotFoundExceptionKey);
        }
    }

    /// <inheritdoc/>
    public async Task<CloudStorageDTO?> DeleteCloudStorage(Guid storageId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var storage = await context.CloudStorages.FindAsync(storageId);
        if (storage is null)
        {
            return null;
        }

        // delete cloud data
        var scheduler = await this.schedulerFactory.GetScheduler();
        await RemoveStorageData.Schedule(scheduler, this.mapper.CloudStorageModelToCloudStorageDto(storage));

        await this.DeleteFailedImports(x => x.StorageId == storageId);

        context.CloudStorages.Remove(storage);
        await context.SaveChangesAsync();

        return this.mapper.CloudStorageModelToCloudStorageDto(storage);
    }

    /// <inheritdoc/>
    public async Task AddCloudFileImportFail(CloudStorageDTO storage, FileInfoDTO fileInfo, string errorMessage, ImportErrorReasonDTO reason = ImportErrorReasonDTO.Other, bool isIgnored = false)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(fileInfo);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var failedCLoudFileImport = new FailedCloudFileImportModel
        {
            StorageId = storage.Id,
            FileInfo = this.mapper.FileInfoDtoToFileInfoModel(fileInfo),
            ErrorMessaget = errorMessage,
            Reason = this.mapper.ImportErrorReasonDtoToImportErrorReason(reason),
            FailedAt = DateTime.UtcNow,
            IsIgnored = isIgnored,
        };

        context.FailedCloudFileImports.Add(failedCLoudFileImport);
        await context.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task<bool> CloudFileImportFailed(CloudStorageDTO storage, IFormFile file)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(file);

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        return await context.FailedCloudFileImports
            .AsNoTracking()
            .Include(x => x.FileInfo)
            .AnyAsync(x => x.StorageId == storage.Id && x.FileInfo.Sha256 == file.Checksum());
    }

    /// <inheritdoc/>
    public async Task<DTOs.PagedResult<FailedCloudFileImportDTO>?> GetFailedImports(Guid storageId, int page, int pageSize, bool ignored = false, string? filter = null)
    {
        var storage = await this.GetStorage(storageId);
        if (storage is null)
        {
            return null;
        }

        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var query = context.FailedCloudFileImports
            .AsNoTracking()
            .Where(x => x.StorageId == storageId && x.IsIgnored == ignored);

        var localPath = this.storage.FullPath(storage, StaticConstants.CloudStorageCloudDataSubPath);
        foreach (var word in (filter ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var escapedWord = word.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
            var pattern = $"%{escapedWord}%";

            // don't search in the path of the cloud directory, because it is the same for all files
            query = query.Where(x =>
                EF.Functions.ILike(x.FileInfo.FilePath.Substring(localPath.Length).Replace(@"\", "/"), pattern, @"\") ||
                EF.Functions.ILike(x.ErrorMessaget.Replace(localPath, string.Empty), pattern, @"\"));
        }

        var failedImports = await query
            .Include(x => x.FileInfo)
            .OrderByDescending(x => x.FailedAt)
                .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new DTOs.PagedResult<FailedCloudFileImportDTO>
        {
            Items = failedImports
                .Select(x => this.mapper.FailedCloudFileImportModelToFailedCloudFileImportDto(x, localPath))
                .ToList(),
            TotalCount = await query.CountAsync(),
        };
    }

    /// <inheritdoc/>
    public async Task IgnoreFailedImports(Guid storageId, List<Guid> failedImportIds)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        // keep the records, otherwise the next scan imports the files again
        await context.FailedCloudFileImports
            .Where(x => x.StorageId == storageId && failedImportIds.Contains(x.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsIgnored, true));
    }

    /// <inheritdoc/>
    public async Task RetryFailedImports(CloudStorageDTO storage, List<Guid> failedImportIds, Action<int, int>? onFileRetried = null, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(failedImportIds);

        await RunExclusive(storage.Id, async () =>
        {
            await this.DeleteFailedImportsOfDeletedFiles(storage.Id);

            for (int i = 0; i < failedImportIds.Count; i++)
            {
                await this.RetryFailedImport(storage.Id, failedImportIds[i], duplicateHandling);
                onFileRetried?.Invoke(failedImportIds.Count, i);
            }
        });
    }

    /// <inheritdoc/>
    public async Task RetryFailedImportsTask(Guid storageId, List<Guid> failedImportIds, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting)
    {
        var storage = await this.GetStorage(storageId);
        if (storage is null)
        {
            throw new InvalidOperationException(StaticConstants.CloudStorageStorageNotFoundExceptionKey);
        }

        // list ignored files again, so the result of the retry is visible
        using var context = await this.dbContextFactory.CreateDbContextAsync();
        await context.FailedCloudFileImports
            .Where(x => x.StorageId == storageId && failedImportIds.Contains(x.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsIgnored, false));

        var scheduler = await this.schedulerFactory.GetScheduler();
        await Tasks.CloudStorage.RetryFailedImports.Schedule(scheduler, storage, failedImportIds, duplicateHandling);
    }

    /// <inheritdoc/>
    public async Task SyncStorage(CloudStorageDTO storage, Action<string>? onOutput = null, Action<Process>? onProcessStarted = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(storage);

        var storageModel = await this.GetStorageModel(storage.Id);
        ArgumentNullException.ThrowIfNull(storageModel);

        var localPath = this.storage.FullPath(storage, StaticConstants.CloudStorageCloudDataSubPath);

        var useExperimentalBisync = await this.dynamicSettings.GetAsync<bool>(StaticConstants.DynamicSettingCloudStorageExperimentalBisync);
        if (useExperimentalBisync.Value && StaticConstants.StoragesSupportRCloneBisync.Contains(storage.Type))
        {
            // use rclone bisync
            await storageModel.ExecuteRCloneCommand(
                this.settings.CloudStorage.RClone,
                [
                    "bisync",
                    $"\"{StaticConstants.CloudStorageRCloneConfigName}:{storage.CloudDirectory}\"",
                    $"\"{localPath}\"",
                    "--resilient",
                    "--recover",
                    "--conflict-resolve=newer",
                    "--max-lock=2m",
                    "--max-delete=100",
                    "--stats=1s",
                    "--stats-log-level=NOTICE",
                    "--use-json-log",
                ],
                this.processUtils,
                onStderr: onOutput,
                onProcessStarted: onProcessStarted,
                cancellationToken: cancellationToken);
        }
        else
        {
            // use rclone sync
            await storageModel.ExecuteRCloneCommand(
                this.settings.CloudStorage.RClone,
                [
                    "sync",
                    $"\"{StaticConstants.CloudStorageRCloneConfigName}:{storage.CloudDirectory}\"",
                    $"\"{localPath}\"",
                    "--stats=1s",
                    "--stats-log-level=NOTICE",
                    "--use-json-log",
                ],
                this.processUtils,
                onStderr: onOutput,
                onProcessStarted: onProcessStarted,
                cancellationToken: cancellationToken);
        }
    }

    /// <inheritdoc/>
    public void DeleteStorageData(CloudStorageDTO storage, bool removeOnlyCloudData = false, Action<string, int, int>? onFileDelete = null)
    {
        ArgumentNullException.ThrowIfNull(storage);

        // remove complete storage directory
        var subpath = string.Empty;
        if (removeOnlyCloudData)
        {
            // only remove synched cloud data, keep config
            subpath = StaticConstants.CloudStorageCloudDataSubPath;
        }

        var storagePath = this.storage.FullPath(storage, subpath);
        if (!Directory.Exists(storagePath))
        {
            // directory is already deleted
            return;
        }

        var files = Directory.EnumerateFiles(storagePath, "*", SearchOption.AllDirectories).ToList();
        for (int i = 0; i < files.Count; i++)
        {
            var file = files[i];

            try
            {
                // try to delete the file
                File.Delete(file);
            }
            catch (Exception ex)
            {
                // keep deleting other files
                this.logger.LogError(ex, "Could not delete file '{File}' in cloud storage", file);
            }

            onFileDelete?.Invoke(file, files.Count, i);
        }

        // try to delete the directory itself
        if (Directory.Exists(storagePath))
        {
            try
            {
                Directory.Delete(storagePath, recursive: true);
            }
            catch (Exception ex)
            {
                _ = this.notifications.AddNotification(
                    "CloudStorageDeleteFailed",
                    titleArgs: [$"{storage.Type}-{storage.CloudOwnerName}"],
                    messageArgs: [storagePath, ex.Message],
                    type: NotificationTypeDto.Warning,
                    severity: NotificationSeverityDto.Low,
                    source: "Cloud Storage");

                this.logger.LogError(ex, "Could not delete directory '{Directory}' in cloud storage", storagePath);
            }
        }
    }

    /// <inheritdoc/>
    public async Task SyncSingleStorageTask(Guid storageId)
    {
        var storage = await this.GetStorage(storageId);
        if (storage is null)
        {
            throw new InvalidOperationException(StaticConstants.CloudStorageStorageNotFoundExceptionKey);
        }

        var scheduler = await this.schedulerFactory.GetScheduler();
        await SyncStorageData.Schedule(scheduler, forSingleStorage: storage);
    }

    /// <inheritdoc/>
    public async Task ScanStorageForBooks(CloudStorageDTO storage, Action<int, int>? onFileScanned = null)
    {
        ArgumentNullException.ThrowIfNull(storage);

        // download new data
        var localPath = this.storage.FullPath(storage, StaticConstants.CloudStorageCloudDataSubPath);

        var files = new List<string>();
        foreach (var extension in this.bookParserManager.SupportedFileEndings())
        {
            files.AddRange(Directory.EnumerateFiles(localPath, $"*.{extension}", SearchOption.AllDirectories));
        }

        await RunExclusive(storage.Id, async () =>
        {
            int j = 0;
            foreach (var filePath in files)
            {
                var file = filePath.ToFile();
                var fileInfo = file.ToFileInfo(filePath);

                // the file changed since its import failed, so import it again
                await this.DeleteFailedImports(x => x.StorageId == storage.Id && x.FileInfo.FilePath == filePath && x.FileInfo.Sha256 != fileInfo.Sha256);

                var fileImported = await this.booksLogic.BookFileExists(file);
                if (fileImported)
                {
                    await this.LinkBooksToStorage(storage.Id, fileInfo.Sha256);

                    // the book was added in another way, so there is nothing left to resolve
                    await this.DeleteFailedImports(x => x.StorageId == storage.Id && x.FileInfo.Sha256 == fileInfo.Sha256 && !x.IsIgnored);
                    continue;
                }

                var fileImportFailedBefore = await this.CloudFileImportFailed(storage, file);
                if (fileImportFailedBefore)
                {
                    await this.UpdateMovedFailedImport(storage, fileInfo);
                    continue;
                }

                string? error;
                var reason = ImportErrorReasonDTO.Other;
                try
                {
                    // import book
                    (error, reason) = await this.ImportFile(file);
                }
                catch (Exception ex)
                {
                    error = ex.Message;

                    _ = this.notifications.AddNotification(
                        "CloudStorageBookImportFailedDuringScan",
                        titleArgs: [$"{storage.Type}-{storage.CloudOwnerName}"],
                        messageArgs: [Path.GetRelativePath(localPath, filePath), ex.Message],
                        type: NotificationTypeDto.Error,
                        severity: NotificationSeverityDto.High,
                        source: "Cloud Storage",
                        link: $"/settings/cloudstorages/{storage.Id}");
                }

                if (error is not null)
                {
                    // the user can still replace the file by the other format from the ignored files
                    var isIgnored = reason == ImportErrorReasonDTO.DifferentFile && await this.IsOtherFormatImported(filePath);
                    await this.AddCloudFileImportFail(storage, fileInfo, error, reason, isIgnored);
                }
                else
                {
                    await this.LinkBooksToStorage(storage.Id, fileInfo.Sha256);
                }

                onFileScanned?.Invoke(files.Count, j);
                j++;
            }

            await this.DeleteFailedImportsOfDeletedFiles(storage.Id);
        });
    }

    /// <inheritdoc/>
    public async Task ScanSingleStorageTask(Guid storageId)
    {
        var storage = await this.GetStorage(storageId);
        if (storage is null)
        {
            throw new InvalidOperationException(StaticConstants.CloudStorageStorageNotFoundExceptionKey);
        }

        var scheduler = await this.schedulerFactory.GetScheduler();
        await ScanForBooks.Schedule(scheduler, forSingleStorage: storage);
    }

    /// <inheritdoc/>
    public async Task DownloadStorageInitially(CloudStorageDTO storage, Action<string>? onOutput = null, Action<Process>? onProcessStarted = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(storage);

        var storageModel = await this.GetStorageModel(storage.Id);
        ArgumentNullException.ThrowIfNull(storageModel);

        var startedNotifications = await this.notifications.AddNotification(
            "CloudStorageInitialDownloadStarted",
            titleArgs: [$"{storage.Type}-{storage.CloudOwnerName}"],
            messageArgs: [storage.CloudDirectory ?? "-"],
            type: NotificationTypeDto.Info,
            severity: NotificationSeverityDto.Low,
            source: "Cloud Storage",
            disableAutoGrouping: true);

        var localPath = this.storage.FullPath(storage, StaticConstants.CloudStorageCloudDataSubPath);
        if (!Directory.Exists(localPath))
        {
            Directory.CreateDirectory(localPath);
        }

        var useExperimentalBisync = await this.dynamicSettings.GetAsync<bool>(StaticConstants.DynamicSettingCloudStorageExperimentalBisync);
        if (useExperimentalBisync.Value && StaticConstants.StoragesSupportRCloneBisync.Contains(storage.Type))
        {
            // use rclone bisync
            await storageModel.ExecuteRCloneCommand(
                this.settings.CloudStorage.RClone,
                [
                    "bisync",
                    $"\"{StaticConstants.CloudStorageRCloneConfigName}:{storage.CloudDirectory}\"",
                    $"\"{localPath}\"",
                    "--resync",
                    "--max-lock=2m",
                    "--stats=1s",
                    "--stats-log-level=NOTICE",
                    "--use-json-log",
                ],
                this.processUtils,
                onStderr: onOutput,
                onProcessStarted: onProcessStarted,
                cancellationToken: cancellationToken);
        }
        else
        {
            // use rclone sync
            await storageModel.ExecuteRCloneCommand(
                this.settings.CloudStorage.RClone,
                [
                    "sync",
                    $"\"{StaticConstants.CloudStorageRCloneConfigName}:{storage.CloudDirectory}\"",
                    $"\"{localPath}\"",
                    "--stats=1s",
                    "--stats-log-level=NOTICE",
                    "--use-json-log",
                ],
                this.processUtils,
                onStderr: onOutput,
                onProcessStarted: onProcessStarted,
                cancellationToken: cancellationToken);
        }

        await this.MarkStorageAsDownloaded(storage.Id);

        foreach (var startedNotification in startedNotifications)
        {
            _ = this.notifications.AddNotification(
                "CloudStorageInitialDownloadFinished",
                type: NotificationTypeDto.Success,
                severity: NotificationSeverityDto.Low,
                source: "Cloud Storage",
                parentId: startedNotification.Id);
        }
    }

    /// <inheritdoc/>
    public async Task CleanStorageDirectory(CloudStorageDTO storage)
    {
        var storagePath = this.storage.FullPath(storage);

        // check if the directory is empty
        var isEmpty = !Directory.EnumerateFileSystemEntries(storagePath).Any();
        if (isEmpty)
        {
            this.logger.LogDebug("Directory is empty, nothing to do.");
            return;
        }

        // schedule task for removing cloud data
        var scheduler = await this.schedulerFactory.GetScheduler();
        await RemoveStorageData.Schedule(scheduler, storage, removeOnlyCloudData: true, options: TaskScheduleOptionsDTO.WaitPreset);
    }

    /// <summary>
    /// Run an import for a storage, after all other imports of this storage are finished.
    /// Otherwise a file that is currently imported would be recorded as an already existing book.
    /// </summary>
    private static async Task RunExclusive(Guid storageId, Func<Task> action)
    {
        var importLock = ImportLocks.GetOrAdd(storageId, _ => new SemaphoreSlim(1, 1));

        await importLock.WaitAsync();
        try
        {
            await action();
        }
        finally
        {
            importLock.Release();
        }
    }

    /// <summary>
    /// Import a file.
    /// </summary>
    /// <returns>The error and its reason, the error is null if the file was imported.</returns>
    private async Task<(string? Error, ImportErrorReasonDTO Reason)> ImportFile(IFormFile file, DuplicateHandlingDTO duplicateHandling = DuplicateHandlingDTO.KeepExisting)
    {
        var result = await this.booksLogic.ImportBookAsync(file, duplicateHandling: duplicateHandling);
        return (result.Errors.Count > 0 ? string.Join("\n", result.Errors) : null, result.ErrorReason);
    }

    /// <summary>
    /// Check if the same file is already imported in another format, e.g. as epub instead of pdf.
    /// </summary>
    private async Task<bool> IsOtherFormatImported(string filePath)
    {
        var name = Path.GetFileNameWithoutExtension(filePath);
        var extension = Path.GetExtension(filePath);
        var otherFormats = Directory.EnumerateFiles(Path.GetDirectoryName(filePath)!)
            .Where(x => string.Equals(Path.GetFileNameWithoutExtension(x), name, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Path.GetExtension(x), extension, StringComparison.OrdinalIgnoreCase));

        foreach (var otherFormat in otherFormats)
        {
            if (await this.booksLogic.BookFileExists(otherFormat.ToFile()))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Remember for all books with this file that it is from the storage, unless they are already linked to one.
    /// Series that are new for the storage are added to the libraries of its profiles.
    /// </summary>
    private async Task LinkBooksToStorage(Guid storageId, string checksum)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        await context.Locations
            .Where(x => x.CloudStorageId == null && x.FileInfo != null && x.FileInfo.Sha256 == checksum)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.CloudStorageId, storageId));

        var newSeriesIds = await context.Books
            .Where(x => x.Location!.FileInfo!.Sha256 == checksum
                && !context.CloudStorageSeries.Any(s => s.StorageId == storageId && s.SeriesId == x.SeriesId))
            .Select(x => x.SeriesId)
            .Distinct()
            .ToListAsync();
        if (newSeriesIds.Count == 0)
        {
            return;
        }

        var userIds = await context.CloudStorageProfiles
            .Where(x => x.StorageId == storageId)
            .Select(x => x.UserId)
            .ToListAsync();
        var existing = await context.LibrarySeries
            .AsNoTracking()
            .Where(x => newSeriesIds.Contains(x.SeriesId) && userIds.Contains(x.UserId))
            .ToListAsync();

        context.CloudStorageSeries.AddRange(newSeriesIds.Select(x => new CloudStorageSeriesModel { StorageId = storageId, SeriesId = x }));
        context.LibrarySeries.AddRange(newSeriesIds
            .SelectMany(seriesId => userIds.Select(userId => new LibrarySeriesModel { SeriesId = seriesId, UserId = userId }))
            .Where(x => !existing.Any(e => e.SeriesId == x.SeriesId && e.UserId == x.UserId)));
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Import a file again that could not be imported before.
    /// </summary>
    private async Task RetryFailedImport(Guid storageId, Guid failedImportId, DuplicateHandlingDTO duplicateHandling)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var fileInfo = await context.FailedCloudFileImports
            .AsNoTracking()
            .Where(x => x.Id == failedImportId && x.StorageId == storageId && !x.IsIgnored)
            .Select(x => x.FileInfo)
            .FirstOrDefaultAsync();

        // the file is already resolved, or currently downloaded again
        if (fileInfo is null || !File.Exists(fileInfo.FilePath))
        {
            return;
        }

        string? error = null;
        var reason = ImportErrorReasonDTO.Other;
        try
        {
            var file = fileInfo.FilePath.ToFile();

            // the file could have been changed since the last scan
            var currentFileInfo = file.ToFileInfo(fileInfo.FilePath);
            await context.FileInfos
                .Where(x => x.Id == fileInfo.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Sha256, currentFileInfo.Sha256)
                    .SetProperty(x => x.FileSizeBytes, currentFileInfo.FileSizeBytes));

            var fileImported = await this.booksLogic.BookFileExists(file);
            if (!fileImported)
            {
                (error, reason) = await this.ImportFile(file, duplicateHandling);
            }

            if (error is null)
            {
                await this.LinkBooksToStorage(storageId, currentFileInfo.Sha256);
            }
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Could not import file '{File}' again", fileInfo.FilePath);
            error = ex.Message;
        }

        if (error is null)
        {
            await this.DeleteFailedImports(x => x.Id == failedImportId);
            return;
        }

        var reasonModel = this.mapper.ImportErrorReasonDtoToImportErrorReason(reason);
        await context.FailedCloudFileImports
            .Where(x => x.Id == failedImportId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.ErrorMessaget, error)
                .SetProperty(x => x.Reason, reasonModel)
                .SetProperty(x => x.FailedAt, DateTime.UtcNow));
    }

    /// <summary>
    /// Delete the records of failed imports, including their file infos.
    /// </summary>
    /// <remarks>
    /// The file infos must not be left behind, because the database cleanup deletes the files of unused file infos.
    /// </remarks>
    private async Task DeleteFailedImports(Expression<Func<FailedCloudFileImportModel, bool>> predicate)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        // the records are deleted by the cascade
        var fileInfoIds = context.FailedCloudFileImports.Where(predicate).Select(x => x.FileInfoId);
        await context.FileInfos
            .Where(x => fileInfoIds.Contains(x.Id))
            .ExecuteDeleteAsync();
    }

    /// <summary>
    /// Delete the records of files that don't exist in the cloud storage anymore.
    /// </summary>
    private async Task DeleteFailedImportsOfDeletedFiles(Guid storageId)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var failedImports = await context.FailedCloudFileImports
            .AsNoTracking()
            .Where(x => x.StorageId == storageId)
            .Select(x => new { x.Id, x.FileInfo.FilePath })
            .ToListAsync();

        var deletedIds = failedImports
            .Where(x => !File.Exists(x.FilePath))
            .Select(x => x.Id)
            .ToList();

        // files are also missing while the storage is downloaded again, so check this last
        if (deletedIds.Count == 0 || !await context.CloudStorages.AnyAsync(x => x.Id == storageId && x.IsDownloaded))
        {
            return;
        }

        await this.DeleteFailedImports(x => deletedIds.Contains(x.Id));
    }

    /// <summary>
    /// Update the path of a failed import, if its file was moved or renamed.
    /// </summary>
    private async Task UpdateMovedFailedImport(CloudStorageDTO storage, FileInfoDTO fileInfo)
    {
        using var context = await this.dbContextFactory.CreateDbContextAsync();

        var failedFiles = await context.FailedCloudFileImports
            .Where(x => x.StorageId == storage.Id && x.FileInfo.Sha256 == fileInfo.Sha256)
            .Select(x => x.FileInfo)
            .ToListAsync();

        if (failedFiles.Any(x => x.FilePath == fileInfo.FilePath))
        {
            return;
        }

        var movedFile = failedFiles.FirstOrDefault(x => !File.Exists(x.FilePath));
        if (movedFile is null)
        {
            return;
        }

        movedFile.FilePath = fileInfo.FilePath;
        await context.SaveChangesAsync();
    }
}
