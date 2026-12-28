// <copyright file="MapperShelvesTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.Mappings;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Shelves;
using KapitelShelf.Data.Models.User;

namespace KapitelShelf.Api.Tests.Mappings;

/// <summary>
/// Unit tests for the shelves mapper.
/// </summary>
[TestFixture]
public class MapperShelvesTests
{
    private Mapper testee;

    /// <summary>
    /// Sets up the mapper instance before each test.
    /// </summary>
    [SetUp]
    public void Setup() => this.testee = Testhelper.CreateMapper();

    /// <summary>
    /// Tests ShelfModelToShelfDto maps all fields, with sorted members and the covers in the order of the shelf.
    /// </summary>
    [Test]
    public void ShelfModelToShelfDto_MapsAllProperties()
    {
        // setup
        var model = new ShelfModel
        {
            Id = Guid.NewGuid(),
            Name = "Shelf",
            Description = "Description",
            Owner = new UserModel { Id = Guid.NewGuid(), Username = "Owner" },
            Members =
            [
                new ShelfMemberModel { User = new UserModel { Username = "Clara" } },
                new ShelfMemberModel { User = new UserModel { Username = "Bob" } },
            ],
            Series =
            [
                NewSeries(5, "F"),
                NewSeries(4, "E"),
                NewSeries(3, "D"),
                NewSeries(2, "C"),
                NewSeries(1, "B", hasCover: false),
                NewSeries(0, "A"),
            ],
        };

        // execute
        var dto = this.testee.ShelfModelToShelfDto(model);

        // assert
        Assert.Multiple(() =>
        {
            Assert.That(dto.Id, Is.EqualTo(model.Id));
            Assert.That(dto.Name, Is.EqualTo("Shelf"));
            Assert.That(dto.Description, Is.EqualTo("Description"));
            Assert.That(dto.Owner.Id, Is.EqualTo(model.Owner.Id));
            Assert.That(string.Join(", ", dto.Members.Select(x => x.Username)), Is.EqualTo("Bob, Clara"));
            Assert.That(dto.TotalSeries, Is.EqualTo(6));
            Assert.That(string.Join(", ", dto.CoverBooks.Select(x => x.Title)), Is.EqualTo("A 2, C 2, D 2, E 2"));
        });
    }

    /// <summary>
    /// Tests ShelfModelToShelfDto throws for a missing model.
    /// </summary>
    [Test]
    public void ShelfModelToShelfDto_ThrowsOnNull() =>
        Assert.Throws<ArgumentNullException>(() => this.testee.ShelfModelToShelfDto(null!));

    private static ShelfSeriesModel NewSeries(int position, string name, bool hasCover = true) => new()
    {
        Position = position,
        Series = new SeriesModel
        {
            Name = name,
            Books = Enumerable.Range(1, 2)
                .Select(number => new BookModel
                {
                    Title = $"{name} {number}",
                    Description = string.Empty,
                    SeriesNumber = number,
                    Cover = hasCover ? new FileInfoModel { FilePath = "cover.png", MimeType = "image/png", Sha256 = string.Empty } : null,
                })
                .ToList(),
        },
    };
}
