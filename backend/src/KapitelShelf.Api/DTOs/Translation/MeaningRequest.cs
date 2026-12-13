// <copyright file="MeaningRequest.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Translation;

/// <summary>
/// A dictionary lookup request.
/// </summary>
public sealed class MeaningRequest
{
    /// <summary>
    /// Gets or sets the selected word.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Word { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the dictionary edition code, or auto for language detection.
    /// </summary>
    [Required]
    [RegularExpression("^(auto|simple|[a-z]{2,3}(-[a-zA-Z0-9]{2,8})*)$")]
    [StringLength(32)]
    public string Language { get; set; } = string.Empty;
}
