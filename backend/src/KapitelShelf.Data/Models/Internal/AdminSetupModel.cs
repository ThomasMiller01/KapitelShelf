// <copyright file="AdminSetupModel.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Data.Models.Internal;

/// <summary>
/// Single installation-wide record for administrator setup.
/// </summary>
public class AdminSetupModel
{
    /// <summary>
    /// Gets or sets the record key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the digest of the randomly generated code.
    /// </summary>
    public byte[]? CodeHash { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether setup is permanently closed.
    /// </summary>
    public bool Completed { get; set; }
}
