// <copyright file="CloudStorageProfileModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data.Models.User;

namespace KapitelShelf.Data.Models.CloudStorage;

/// <summary>
/// The cloud storage profile model, a profile whose library receives the books of a storage.
/// </summary>
public class CloudStorageProfileModel
{
    /// <summary>
    /// Gets or sets the storage id.
    /// </summary>
    public Guid StorageId { get; set; }

    /// <summary>
    /// Gets or sets the storage.
    /// </summary>
    public virtual CloudStorageModel Storage { get; set; } = null!;

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the user.
    /// </summary>
    public virtual UserModel User { get; set; } = null!;
}
