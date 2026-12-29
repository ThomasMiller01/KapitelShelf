// <copyright file="FailedBookEditDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// A book that could not be edited.
/// </summary>
/// <param name="Id">The id, as it was requested.</param>
/// <param name="Error">Why it failed.</param>
public record FailedBookEditDTO(string Id, string Error);
