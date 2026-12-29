// <copyright file="Mapper.CloudStorages.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.CloudStorage.RClone;
using KapitelShelf.Data.Models.CloudStorage;
using Riok.Mapperly.Abstractions;

namespace KapitelShelf.Api.Mappings;

/// <summary>
/// The cloudstorages mapper.
/// </summary>
public sealed partial class Mapper
{
    /// <summary>
    /// Map a cloud configuration model to a cloud configuration dto.
    /// </summary>
    /// <param name="model">The cloud configuration model.</param>
    /// <returns>The cloud configuration dto.</returns>
    public partial CloudConfigurationDTO CloudConfigurationModelToCloudConfigurationDto(CloudConfigurationModel model);

    /// <summary>
    /// Map a cloudstorage model to a cloudstorage dto.
    /// </summary>
    /// <param name="model">The cloudstorage model.</param>
    /// <returns>The cloudstorage dto.</returns>
    [MapperIgnoreSource(nameof(CloudStorageModel.RCloneConfig))]
    [MapperIgnoreTarget(nameof(CloudStorageDTO.FailedImportsCount))]
    [MapperIgnoreTarget(nameof(CloudStorageDTO.Profiles))]
    public partial CloudStorageDTO CloudStorageModelToCloudStorageDto(CloudStorageModel model);

    /// <summary>
    /// The cloudstorage
    /// </summary>
    /// <param name="dto"></param>
    /// <returns></returns>
    [MapperIgnoreTarget(nameof(CloudStorageModel.RCloneConfig))]
    [MapperIgnoreSource(nameof(CloudStorageDTO.FailedImportsCount))]
    [MapperIgnoreSource(nameof(CloudStorageDTO.Profiles))]
    public partial CloudStorageModel CloudStorageDtoToCloudStorageModel(CloudStorageDTO dto);

    /// <summary>
    /// Map a failed cloud file import model to a failed cloud file import dto.
    /// </summary>
    /// <param name="model">The failed cloud file import model.</param>
    /// <param name="cloudDataPath">The local path of the cloud directory, which is hidden from the result.</param>
    /// <returns>The failed cloud file import dto.</returns>
    public FailedCloudFileImportDTO FailedCloudFileImportModelToFailedCloudFileImportDto(FailedCloudFileImportModel model, string cloudDataPath)
    {
        ArgumentNullException.ThrowIfNull(model);

        var relativePath = Path.GetRelativePath(cloudDataPath, model.FileInfo.FilePath);
        if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
        {
            // never expose paths outside of the cloud directory, e.g. after the data directory was moved
            relativePath = Path.GetFileName(relativePath);
        }

        var folder = Path.GetDirectoryName(relativePath) ?? string.Empty;

        return new FailedCloudFileImportDTO
        {
            Id = model.Id,
            FileName = Path.GetFileName(relativePath),
            Folder = $"/{folder.Replace(Path.DirectorySeparatorChar, '/')}",
            FileSizeBytes = model.FileInfo.FileSizeBytes,
            ErrorMessage = model.ErrorMessaget.Replace(cloudDataPath, string.Empty, StringComparison.Ordinal),
            Reason = this.ImportErrorReasonToImportErrorReasonDto(model.Reason),
            FailedAt = model.FailedAt,
        };
    }

    /// <summary>
    /// Map an import error reason to an import error reason dto.
    /// </summary>
    /// <param name="reason">The import error reason.</param>
    /// <returns>The import error reason dto.</returns>
    public partial ImportErrorReasonDTO ImportErrorReasonToImportErrorReasonDto(ImportErrorReason reason);

    /// <summary>
    /// Map an import error reason dto to an import error reason.
    /// </summary>
    /// <param name="dto">The import error reason dto.</param>
    /// <returns>The import error reason.</returns>
    public partial ImportErrorReason ImportErrorReasonDtoToImportErrorReason(ImportErrorReasonDTO dto);

    /// <summary>
    /// Map a cloud type dto to a cloud type.
    /// </summary>
    /// <param name="dto">The cloud type dto.</param>
    /// <returns>The cloud type.</returns>
    public partial CloudType CloudTypeDtoToCloudType(CloudTypeDTO dto);

    /// <summary>
    /// Map a cloud type to a cloud type dto.
    /// </summary>
    /// <param name="type">The cloud type.</param>
    /// <returns>The cloud type dto.</returns>
    public partial CloudTypeDTO CloudTypeToCloudTypeDto(CloudType type);

    /// <summary>
    /// Map a rclone list json dto to a cloudstorage directory dto.
    /// </summary>
    /// <param name="dto">The rclone list json dto.</param>
    /// <returns>The cloudstorage directory dto.</returns>
    [MapperIgnoreSource(nameof(RCloneListJsonDTO.IsDir))]
    [MapperIgnoreSource(nameof(RCloneListJsonDTO.MimeType))]
    [MapperIgnoreSource(nameof(RCloneListJsonDTO.Size))]
    [MapperIgnoreSource(nameof(RCloneListJsonDTO.ModTime))]
    [MapperIgnoreTarget(nameof(CloudStorageDirectoryDTO.ModifiedTime))]
    [MapProperty(nameof(RCloneListJsonDTO.ID), nameof(CloudStorageDirectoryDTO.Id))]
    public partial CloudStorageDirectoryDTO RCloneListJsonDtoToCloudStorageDirectoryDtoCore(RCloneListJsonDTO dto);

    /// <summary>
    /// Map an RClone list JSON DTO to a CloudStorageDirectoryDTO, with manual conversion for ModifiedTime.
    /// </summary>
    /// <param name="dto">The RClone list JSON DTO.</param>
    /// <returns>The CloudStorageDirectoryDTO.</returns>
    [UserMapping(Default = true)]
    public CloudStorageDirectoryDTO RCloneListJsonDtoToCloudStorageDirectoryDto(RCloneListJsonDTO dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var target = this.RCloneListJsonDtoToCloudStorageDirectoryDtoCore(dto);

        // manual field: parse modification time
        if (!string.IsNullOrWhiteSpace(dto.ModTime)
            && DateTime.TryParse(dto.ModTime, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            target.ModifiedTime = parsed.ToUniversalTime();
        }

        return target;
    }
}
