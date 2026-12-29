// <copyright file="CSVParserTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text;
using KapitelShelf.Api.DTOs.Location;
using KapitelShelf.Api.Logic.BookParser;

namespace KapitelShelf.Api.Tests.Logic.BookParser;

/// <summary>
/// Unit tests for the CSVParser class.
/// </summary>
[TestFixture]
public class CSVParserTests
{
    /// <summary>
    /// Tests that ParseBulk supports one or multiple authors per book.
    /// </summary>
    /// <param name="author">The value of the author column.</param>
    /// <param name="expected">The expected authors.</param>
    /// <returns>A task.</returns>
    [TestCase("Jane Doe", new[] { "Jane|Doe" })]
    [TestCase("Doe, Jane", new[] { "Jane|Doe" })]
    [TestCase("Jane", new[] { "Jane|" })]
    [TestCase("Zoe Roe;Jane Doe", new[] { "Zoe|Roe", "Jane|Doe" })]
    [TestCase("Doe, Jane; Mary Ann Smith ;; Plato;", new[] { "Jane|Doe", "Mary Ann|Smith", "Plato|" })]
    [TestCase("", new string[0])]
    [TestCase(";", new string[0])]
    public async Task ParseBulk_ParsesAuthors(string author, string[] expected)
    {
        // Setup
        var csv = "Title,Description,Author,ReleaseDate,SeriesName,SeriesNumber,Pages,Tags,Categories,LocationType,LocationValue\n"
            + $"My Title,My Description,\"{author}\",,,,100,,,,\n";
        using var file = new BookParserHelper.InMemoryFormFile(Encoding.UTF8.GetBytes(csv), "books.csv");

        // Execute
        var result = await new CSVParser().ParseBulk(file);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result[0].Book.Authors.Select(x => $"{x.FirstName}|{x.LastName}"), Is.EqualTo(expected));
            Assert.That(result[0].Book.PageNumber, Is.EqualTo(100));
        });
    }

    /// <summary>
    /// Tests that ParseBulk reads all columns, also if fields are quoted, empty or missing.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ParseBulk_ParsesAllColumns()
    {
        // Setup
        var csv = "\uFEFFTitle,Description,Author,ReleaseDate,SeriesName,SeriesNumber,Pages,Tags,Categories,LocationType,LocationValue\r\n"
            + "  Über uns ,\"A \"\"quoted\"\", long\nDescription\",Jane Doe,2020-05-17T00:00:00Z,My Series,3,250,\"tag1, tag2\",Fantasy,Kindle,https://example.com/book\r\n"
            + "\r\n"
            + ",No title,,,,,,,,,\r\n"
            + "Only a title\r\n";
        using var file = new BookParserHelper.InMemoryFormFile(Encoding.UTF8.GetBytes(csv), "books.csv");

        // Execute
        var result = await new CSVParser().ParseBulk(file);

        // Assert
        Assert.That(string.Join("|", result.Select(x => x.Book.Title)), Is.EqualTo("Über uns|Only a title"));
        var book = result[0].Book;
        Assert.Multiple(() =>
        {
            Assert.That(book.Description, Does.StartWith("A \"quoted\", long").And.EndWith("Description"));
            Assert.That(book.ReleaseDate, Is.EqualTo(new DateTime(2020, 5, 17, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(book.Series!.Name, Is.EqualTo("My Series"));
            Assert.That(book.SeriesNumber, Is.EqualTo(3));
            Assert.That(book.PageNumber, Is.EqualTo(250));
            Assert.That(string.Join("|", book.Tags.Select(x => x.Name)), Is.EqualTo("tag1|tag2"));
            Assert.That(book.Categories.Single().Name, Is.EqualTo("Fantasy"));
            Assert.That(book.Location!.Type, Is.EqualTo(LocationTypeDTO.Kindle));
            Assert.That(book.Location.Url, Is.EqualTo("https://example.com/book"));
            Assert.That(result[1].Book.Series, Is.Null);
            Assert.That(result[1].Book.Authors, Is.Empty);
        });
    }
}
