// <copyright file="BookMetadataFilterDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

namespace KapitelShelf.Api.DTOs.Book;

/// <summary>
/// Only keep books with this metadata. The names must match exactly, but ignore the case.
/// </summary>
/// <param name="Author">The full name of an author, or null for all.</param>
/// <param name="Category">The name of a category, or null for all.</param>
/// <param name="Tag">The name of a tag, or null for all.</param>
public record BookMetadataFilterDTO(string? Author = null, string? Category = null, string? Tag = null);
