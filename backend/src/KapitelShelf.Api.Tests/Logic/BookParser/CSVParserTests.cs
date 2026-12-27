// <copyright file="CSVParserTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text;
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
}
