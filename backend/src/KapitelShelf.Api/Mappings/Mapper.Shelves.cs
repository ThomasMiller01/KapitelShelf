// <copyright file="Mapper.Shelves.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Shelf;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Shelves;

namespace KapitelShelf.Api.Mappings;

/// <summary>
/// The shelves mapper.
/// </summary>
public sealed partial class Mapper
{
    private const int MaxCoverBooks = 4;

    /// <summary>
    /// Map a shelf model to a shelf dto.
    /// </summary>
    /// <param name="model">The shelf model.</param>
    /// <returns>The shelf dto.</returns>
    public ShelfDTO ShelfModelToShelfDto(ShelfModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return new ShelfDTO
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            Owner = this.UserModelToUserDto(model.Owner),
            Members = model.Members
                .Select(x => this.UserModelToUserDto(x.User))
                .OrderBy(x => x.Username)
                .ToList(),
            TotalSeries = model.Series.Count,

            // the last volume with a cover of the first series
            CoverBooks = model.Series
                .OrderBy(x => x.Position)
                .Select(x => x.Series.Books
                    .Where(b => b.Cover is not null)
                    .MaxBy(b => b.SeriesNumber))
                .OfType<BookModel>()
                .Take(MaxCoverBooks)
                .Select(this.BookModelToBookDto)
                .ToList(),
        };
    }
}
