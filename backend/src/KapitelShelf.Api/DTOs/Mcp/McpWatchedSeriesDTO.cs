// <copyright file="McpWatchedSeriesDTO.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;

namespace KapitelShelf.Api.DTOs.Mcp;

/// <summary>
/// A series on the watchlist, as shown to an AI assistant.
/// </summary>
/// <param name="SeriesId">The id of the series.</param>
/// <param name="SeriesName">The name of the series.</param>
/// <param name="NewVolumes">The volumes that are not in KapitelShelf yet.</param>
public record McpWatchedSeriesDTO(
    Guid SeriesId,
    string SeriesName,
    [property: Description("Volumes that were found online, but are not in KapitelShelf yet.")] IReadOnlyList<McpNewVolumeDTO> NewVolumes);
