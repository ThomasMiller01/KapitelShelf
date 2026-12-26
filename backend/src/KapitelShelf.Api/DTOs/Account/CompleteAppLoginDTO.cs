// <copyright file="CompleteAppLoginDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel.DataAnnotations;

namespace KapitelShelf.Api.DTOs.Account;

/// <summary>
/// Completes an external login that the mobile app started in the browser.
/// </summary>
public class CompleteAppLoginDTO
{
    /// <summary>
    /// Gets or sets the one-time code that the browser returned to the app.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Code { get; set; } = null!;

    /// <summary>
    /// Gets or sets the secret of the app that belongs to the challenge the login was started with.
    /// </summary>
    [Required]
    [MaxLength(256)]
    public string Verifier { get; set; } = null!;
}
