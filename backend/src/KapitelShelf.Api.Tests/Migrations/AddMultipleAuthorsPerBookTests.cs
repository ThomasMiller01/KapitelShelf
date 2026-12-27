// <copyright file="AddMultipleAuthorsPerBookTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Migrations;

/// <summary>
/// Tests for the AddMultipleAuthorsPerBook migration.
/// </summary>
[TestFixture]
public class AddMultipleAuthorsPerBookTests
{
    private const string PreviousMigration = "AddIdentityManagement";

    private PostgreSqlContainer postgres;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder()
            .WithDatabase("kapitelshelf")
            .WithUsername("kapitelshelf")
            .WithPassword("kapitelshelf")
            .WithImage("postgres:16.8")
            .Build();

        await this.postgres.StartAsync();
    }

    /// <summary>
    /// Teardown database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup() => await this.postgres.DisposeAsync();

    /// <summary>
    /// Tests that existing authors become the main author, and that the main author is kept when reverting.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Migration_KeepsExistingAuthors()
    {
        // Setup
        var options = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;
        using var context = new KapitelShelfDBContext(options);
        var migrator = context.GetService<IMigrator>();

        var seriesId = Guid.NewGuid();
        var author1 = Guid.NewGuid();
        var author2 = Guid.NewGuid();
        var book1 = Guid.NewGuid();
        var book2 = Guid.NewGuid();
        var withoutAuthor = Guid.NewGuid();

        await migrator.MigrateAsync(PreviousMigration);
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO "Series" ("Id", "Name", "CreatedAt", "UpdatedAt") VALUES ({seriesId}, 'Series', now(), now());
            INSERT INTO "Authors" ("Id", "FirstName", "LastName", "CreatedAt", "UpdatedAt") VALUES
                ({author1}, 'Jane', 'Doe', now(), now()),
                ({author2}, 'John', 'Roe', now(), now());
            INSERT INTO "Books" ("Id", "Title", "Description", "SeriesId", "SeriesNumber", "AuthorId", "CreatedAt", "UpdatedAt") VALUES
                ({book1}, 'Book 1', '', {seriesId}, 1, {author1}, now(), now()),
                ({book2}, 'Book 2', '', {seriesId}, 2, {author1}, now(), now()),
                ({withoutAuthor}, 'Book 3', '', {seriesId}, 3, NULL, now(), now());
            """);

        // Execute
        await migrator.MigrateAsync();

        // Assert
        var bookAuthors = await context.BookAuthors.AsNoTracking().ToListAsync();
        var view = await context.BookSearchView.AsNoTracking().ToDictionaryAsync(x => x.Id);
        Assert.Multiple(() =>
        {
            Assert.That(bookAuthors.Select(x => (x.BookId, x.AuthorId, x.Position)), Is.EquivalentTo([(book1, author1, 0), (book2, author1, 0)]));
            Assert.That(view, Has.Count.EqualTo(3));
            Assert.That(view[book1].AuthorNames, Is.EqualTo("Jane Doe"));
            Assert.That(view[book1].MainAuthorName, Is.EqualTo("Jane Doe"));
            Assert.That(view[withoutAuthor].MainAuthorName, Is.Empty);
        });

        // Execute, revert with a new main author
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO "BookAuthors" ("BookId", "AuthorId", "Position") VALUES ({book1}, {author2}, -1);
            """);
        await migrator.MigrateAsync(PreviousMigration);

        // Assert
        var authorIds = await context.Database
            .SqlQuery<Guid?>($"""SELECT "AuthorId" AS "Value" FROM "Books" ORDER BY "SeriesNumber" """)
            .ToListAsync();
        var authorNames = await context.Database
            .SqlQuery<string>($"""SELECT "AuthorNames" AS "Value" FROM "BookSearchView" ORDER BY "Title" """)
            .ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(authorIds, Is.EqualTo(new Guid?[] { author2, author1, null }));
            Assert.That(authorNames, Is.EqualTo(["John Roe", "Jane Doe", string.Empty]));
        });
    }
}
