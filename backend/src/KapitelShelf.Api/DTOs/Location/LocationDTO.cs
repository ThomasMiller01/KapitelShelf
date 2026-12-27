// <copyright file="LocationDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.FileInfo;

namespace KapitelShelf.Api.DTOs.Location
{
    /// <summary>
    /// The location dto.
    /// </summary>
    public class LocationDTO
    {
        /// <summary>
        /// Gets or sets the locaiton id.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the type.
        /// </summary>
        public LocationTypeDTO Type { get; set; }

        /// <summary>
        /// Gets or sets the url.
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// Gets or sets the fileinfo.
        /// </summary>
        public FileInfoDTO? FileInfo { get; set; }

        /// <summary>
        /// Gets or sets the id of the cloud storage that contains the file.
        /// </summary>
        /// <remarks>
        /// This is set by the cloud storage scan and ignored when updating a book.
        /// </remarks>
        public Guid? CloudStorageId { get; set; }

        /// <summary>
        /// Gets or sets the type of the cloud storage that contains the file.
        /// </summary>
        public CloudTypeDTO? CloudStorageType { get; set; }
    }
}
