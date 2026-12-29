// <copyright file="Mapper.Mcp.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Mcp;

namespace KapitelShelf.Api.Mappings;

/// <summary>
/// The MCP mapper. Leaves out data that an AI assistant does not need, such as file paths and other profiles.
/// </summary>
public sealed partial class Mapper
{
    /// <summary>
    /// Map a book dto to a book for an AI assistant.
    /// </summary>
    /// <param name="dto">The book dto.</param>
    /// <returns>The book.</returns>
    public static McpBookDTO BookDtoToMcpBookDto(BookDTO dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new McpBookDTO(
            dto.Id,
            dto.Title,
            dto.Authors.Select(AuthorDtoToName).ToList(),
            dto.Series?.Id,
            dto.Series?.Name,
            dto.SeriesNumber,
            dto.ReleaseDate,
            dto.PageNumber,
            dto.Categories.Select(x => x.Name).ToList(),
            dto.Tags.Select(x => x.Name).ToList());
    }

    /// <summary>
    /// Map a book dto to the book details for an AI assistant.
    /// </summary>
    /// <param name="dto">The book dto.</param>
    /// <param name="userId">The profile whose rating and notes are included.</param>
    /// <returns>The book details.</returns>
    public static McpBookDetailsDTO BookDtoToMcpBookDetailsDto(BookDTO dto, Guid userId)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var own = dto.UserMetadata.FirstOrDefault(x => x.UserId == userId);
        return new McpBookDetailsDTO(
            BookDtoToMcpBookDto(dto),
            dto.Description,
            dto.Location?.Type.ToString(),
            dto.Rating,
            own?.Rating,
            own?.Notes,
            dto.Libraries.Any(x => x.Id == userId));
    }

    internal static string AuthorDtoToName(AuthorDTO dto) => $"{dto.FirstName} {dto.LastName}".Trim();
}
