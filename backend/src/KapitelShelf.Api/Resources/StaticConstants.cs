// <copyright file="StaticConstants.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.Location;

namespace KapitelShelf.Api.Resources
{
    /// <summary>
    /// The static constants.
    /// </summary>
    public class StaticConstants
    {
        /// <summary>
        /// The name of the database.
        /// </summary>
        public static readonly string DatabaseName = "kapitelshelf";

        /// <summary>
        /// The key for the duplicate item exception.
        /// </summary>
        public static readonly string DuplicateExceptionKey = "DUPLICATE";

        /// <summary>
        /// The text for the exception, when amazon blocked us.
        /// </summary>
        public static readonly string MetadataScrapingBlockedKey = "METADATA_SCRAPING_BLOCKED";

        /// <summary>
        /// The text for the exception, when a metadata source is missing its configuration.
        /// </summary>
        public static readonly string MetadataSourceNotConfiguredKey = "METADATA_SOURCE_NOT_CONFIGURED";

        /// <summary>
        /// The key for the invalid setting value type exception.
        /// </summary>
        public static readonly string InvalidSettingValueType = "INVALID_SETTING_VALUE_TYPE";

        /// <summary>
        /// The maximum number of search suggestions to return.
        /// </summary>
        public static readonly int MaxSearchSuggestions = 12;

        /// <summary>
        /// The cloud storage configuration directory subpath.
        /// </summary>
        public static readonly string CloudStorageConfigurationSubPath = "cloudstorage";

        /// <summary>
        /// The cloud storage cloud data subpath.
        /// </summary>
        public static readonly string CloudStorageCloudDataSubPath = "clouddata";

        /// <summary>
        /// The cloud storage rclone filename.
        /// </summary>
        public static readonly string CloudStorageRCloneFileName = "rclone.conf";

        /// <summary>
        /// The name of the rclone config.
        /// </summary>
        public static readonly string CloudStorageRCloneConfigName = "kapitelshelf";

        /// <summary>
        /// The the cloud storage directory not found exception.
        /// </summary>
        public static readonly string CloudStorageDirectoryNotFoundExceptionKey = "CLOUDSTORAGE_DIRECTORY_NOT_FOUND";

        /// <summary>
        /// The cloud storage storage not found exception.
        /// </summary>
        public static readonly string CloudStorageStorageNotFoundExceptionKey = "CLOUDSTORAGE_STORAGE_NOT_FOUND";

        /// <summary>
        /// List of cloud storage types that support rclone bisync.
        /// </summary>
        public static readonly List<CloudTypeDTO> StoragesSupportRCloneBisync = [
            CloudTypeDTO.OneDrive,
        ];

        /// <summary>
        /// Dynamic setting cloudstorage experimental bisync.
        /// </summary>
        public static readonly string DynamicSettingCloudStorageExperimentalBisync = "cloudstorage.rclone.experimental-bisync";

        /// <summary>
        /// The automatic watchlist updates setting.
        /// </summary>
        public static readonly string DynamicSettingWatchlistAutomaticUpdates = "watchlist.automatic-updates";

        /// <summary>
        /// Dynamic setting metadata google books api key.
        /// </summary>
        public static readonly string DynamicSettingMetadataGoogleBooksApiKey = "metadata.googlebooks.api-key";

        /// <summary>
        /// Dynamic setting ai enabled features.
        /// </summary>
        public static readonly string DynamicSettingAiEnabledFeatures = "ai.enabled.features";

        /// <summary>
        /// Dynamic setting ai provider.
        /// </summary>
        public static readonly string DynamicSettingAiProvider = "ai.provider";

        /// <summary>
        /// Dynamic setting ai provider configured.
        /// </summary>
        public static readonly string DynamicSettingAiProviderConfigured = "ai.provider.configured";

        /// <summary>
        /// Dynamic setting ai ollama url.
        /// </summary>
        public static readonly string DynamicSettingAiOllamaUrl = "ai.ollama.url";

        /// <summary>
        /// Dynamic setting ai ollama model.
        /// </summary>
        public static readonly string DynamicSettingAiOllamaModel = "ai.ollama.model";

        /// <summary>
        /// Dynamic setting mcp enabled.
        /// </summary>
        public static readonly string DynamicSettingMcpEnabled = "mcp.enabled";

        /// <summary>
        /// Dynamic setting mcp allow deletes.
        /// </summary>
        public static readonly string DynamicSettingMcpAllowDeletes = "mcp.allow-deletes";

        /// <summary>
        /// List of dynamic settings that contain secrets and are only visible to administrators.
        /// </summary>
        public static readonly List<string> SecretDynamicSettings = [
            DynamicSettingMetadataGoogleBooksApiKey,
        ];

        /// <summary>
        /// List of locations that support series watchlist.
        /// </summary>
        public static readonly List<LocationTypeDTO> LocationsSupportSeriesWatchlist = [
            LocationTypeDTO.Kindle,
        ];
    }
}
