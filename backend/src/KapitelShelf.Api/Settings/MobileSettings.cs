// <copyright file="MobileSettings.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.Settings;

/// <summary>
/// Settings for the mobile app.
/// </summary>
public class MobileSettings
{
    /// <summary>
    /// Gets or sets the url that opens the mobile app.
    /// </summary>
    public string AppUrl { get; set; } = null!;

    /// <summary>
    /// Gets or sets the origin of requests from the mobile app.
    /// </summary>
    public string AppOrigin { get; set; } = null!;
}
