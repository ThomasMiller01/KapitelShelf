// <copyright file="AddProfileLibrariesTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Migrations;

/// <summary>
/// Tests for the AddProfileLibraries and ConvertLibrariesToSeries migrations.
/// </summary>
[TestFixture]
public class AddProfileLibrariesTests
{
    /// <summary>
    /// Tests that all existing series and cloud storages are assigned to all existing profiles.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Migration_AssignsSeriesAndStoragesToAllProfiles()
    {
        // Setup
        await using var postgres = new PostgreSqlBuilder().WithImage("postgres:16.8").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;
        using var context = new KapitelShelfDBContext(options);
        var migrator = context.GetService<IMigrator>();

        var (jane, tom) = (Guid.NewGuid(), Guid.NewGuid());
        var (seriesId, otherSeriesId, locationId, storageId) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (book, cloudBook, otherBook) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await migrator.MigrateAsync("AddShelves");
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO "Profiles" ("Id", "Username", "Color", "Image") VALUES ({jane}, 'Jane', '', 0), ({tom}, 'Tom', '', 0);
            INSERT INTO "CloudStorages" ("Id", "Type", "NeedsReAuthentication", "RCloneConfig", "CloudOwnerEmail", "CloudOwnerName", "IsDownloaded")
                VALUES ({storageId}, 0, false, '', 'owner', 'owner', true);
            INSERT INTO "Locations" ("Id", "Type", "CloudStorageId") VALUES ({locationId}, 1, {storageId});
            INSERT INTO "Series" ("Id", "Name", "CreatedAt", "UpdatedAt") VALUES ({seriesId}, 'Series', now(), now()), ({otherSeriesId}, 'Other', now(), now());
            INSERT INTO "Books" ("Id", "Title", "Description", "SeriesId", "SeriesNumber", "LocationId", "IsPageNumberEstimated", "CreatedAt", "UpdatedAt") VALUES
                ({book}, 'Book 1', '', {seriesId}, 1, NULL, false, now(), now()),
                ({cloudBook}, 'Book 2', '', {seriesId}, 2, {locationId}, false, now(), now()),
                ({otherBook}, 'Book 3', '', {otherSeriesId}, 1, NULL, false, now(), now());
            """);

        // Execute
        await migrator.MigrateAsync("AddProfileLibraries");

        // already removed before the libraries are converted
        await context.Database.ExecuteSqlAsync($"""
            DELETE FROM "LibraryBooks" WHERE "UserId" = {tom} AND "BookId" IN ({book}, {otherBook});
            """);
        await migrator.MigrateAsync();

        // Assert
        var librarySeries = await context.LibrarySeries.Select(x => new { x.UserId, x.SeriesId }).ToListAsync();
        var profiles = await context.CloudStorageProfiles.Select(x => new { x.StorageId, x.UserId }).ToListAsync();
        var storageSeries = await context.CloudStorageSeries.Select(x => new { x.StorageId, x.SeriesId }).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(librarySeries.Select(x => (x.UserId, x.SeriesId)), Is.EquivalentTo([(jane, seriesId), (jane, otherSeriesId), (tom, seriesId)]));
            Assert.That(profiles.Select(x => (x.StorageId, x.UserId)), Is.EquivalentTo([(storageId, jane), (storageId, tom)]));
            Assert.That(storageSeries.Select(x => (x.StorageId, x.SeriesId)), Is.EquivalentTo([(storageId, seriesId)]));
        });
    }
}
