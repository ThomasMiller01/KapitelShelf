// <copyright file="Mapper.Mcp.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Author;
using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.DTOs.Watchlist;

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
    /// <param name="userId">The profile whose rating is included.</param>
    /// <returns>The book.</returns>
    public static McpBookDTO BookDtoToMcpBookDto(BookDTO dto, Guid userId)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new McpBookDTO(
            dto.Id,
            dto.Title,
            dto.Authors.Select(AuthorDtoToName).ToList(),
            dto.Categories.Select(x => x.Name).ToList(),
            dto.Tags.Select(x => x.Name).ToList(),
            dto.Series?.Id,
            dto.Series?.Name,
            dto.SeriesNumber,
            ToDateOnly(dto.ReleaseDate),
            dto.PageNumber,
            dto.UserMetadata.FirstOrDefault(x => x.UserId == userId)?.Rating,
            dto.Rating);
    }

    /// <summary>
    /// Map a book dto to the book details for an AI assistant.
    /// </summary>
    /// <param name="dto">The book dto.</param>
    /// <param name="userId">The profile whose rating and notes are included.</param>
    /// <param name="url">The page of the book in the frontend.</param>
    /// <returns>The book details.</returns>
    public static McpBookDetailsDTO BookDtoToMcpBookDetailsDto(BookDTO dto, Guid userId, string? url)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new McpBookDetailsDTO(
            BookDtoToMcpBookDto(dto, userId),
            dto.Description,
            dto.Libraries.Any(x => x.Id == userId),
            dto.Location?.Type.ToString(),
            dto.UserMetadata.FirstOrDefault(x => x.UserId == userId)?.Notes,
            url);
    }

    /// <summary>
    /// Map a watchlist dto to a watched series for an AI assistant.
    /// </summary>
    /// <param name="dto">The watchlist dto.</param>
    /// <returns>The watched series.</returns>
    public static McpWatchedSeriesDTO WatchlistDtoToMcpWatchedSeriesDto(WatchlistDTO dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new McpWatchedSeriesDTO(
            dto.Series.Id,
            dto.Series.Name,
            dto.Items
                .Select(x => new McpNewVolumeDTO(
                    x.Title,
                    x.Authors.Select(AuthorDtoToName).ToList(),
                    x.SeriesNumber,
                    ToDateOnly(x.ReleaseDate),
                    x.Location?.Url))
                .ToList());
    }

    internal static string AuthorDtoToName(AuthorDTO dto) => $"{dto.FirstName} {dto.LastName}".Trim();

    // Release dates are stored as midnight in the time zone of the user, for example 22:00 UTC on the previous day.
    internal static DateOnly? ToDateOnly(DateTime? date) => date is null ? null : DateOnly.FromDateTime(date.Value.AddHours(12));
}
