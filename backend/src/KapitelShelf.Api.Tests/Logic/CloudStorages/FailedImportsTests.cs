// <copyright file="FailedImportsTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.DTOs.FileInfo;
using KapitelShelf.Api.Extensions;
using KapitelShelf.Api.Logic.CloudStorages;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.Storage;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Api.Resources;
using KapitelShelf.Api.Settings;
using KapitelShelf.Api.Utils;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.CloudStorage;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Quartz;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic.CloudStorages;

/// <summary>
/// Unit tests for the failed imports of CloudStoragesLogic using a real PostgreSQL database.
/// </summary>
[TestFixture]
public class FailedImportsTests
{
    private const string DuplicateError = "Title: A book with this title (or location) already exists";

    private PostgreSqlContainer postgres;
    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private IBooksLogic booksLogic;
    private INotificationsLogic notificationsLogic;
    private ISchedulerFactory schedulerFactory;
    private Mapper mapper;
    private string cloudDirectory;
    private CloudStorageDTO storage;
    private CloudStoragesLogic testee;

    /// <summary>
    /// Setup database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16.8")
            .WithDatabase("kapitelshelf")
            .WithUsername("kapitelshelf")
            .WithPassword("kapitelshelf")
            .Build();

        await this.postgres.StartAsync();

        this.dbOptions = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;

        using var context = new KapitelShelfDBContext(this.dbOptions);
        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Teardown database container.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup() => await this.postgres.DisposeAsync();

    /// <summary>
    /// Sets up the testee, a downloaded storage and its cloud directory before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        this.cloudDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(this.cloudDirectory);

        this.mapper = Testhelper.CreateMapper();
        var storageModel = new CloudStorageModel
        {
            CloudOwnerEmail = "owner".Unique(),
            CloudOwnerName = "owner",
            RCloneConfig = "rclone.conf",
            IsDownloaded = true,
        };
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.CloudStorages.Add(storageModel);
            await context.SaveChangesAsync();
        }

        this.storage = this.mapper.CloudStorageModelToCloudStorageDto(storageModel);

        var dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(new KapitelShelfDBContext(this.dbOptions)));

        var cloudStorage = Substitute.For<ICloudStorage>();
        cloudStorage.FullPath(Arg.Any<CloudStorageDTO>(), StaticConstants.CloudStorageCloudDataSubPath).Returns(this.cloudDirectory);

        var bookParserManager = Substitute.For<IBookParserManager>();
        bookParserManager.SupportedFileEndings().Returns(["epub"]);

        this.booksLogic = Substitute.For<IBooksLogic>();
        this.booksLogic.BookFileExists(Arg.Any<IFormFile>()).Returns(false);

        this.notificationsLogic = Substitute.For<INotificationsLogic>();
        this.schedulerFactory = Substitute.For<ISchedulerFactory>();
        this.schedulerFactory.GetScheduler().Returns(Substitute.For<IScheduler>());

        this.testee = new CloudStoragesLogic(
            dbContextFactory,
            this.mapper,
            new KapitelShelfSettings(),
            this.schedulerFactory,
            Substitute.For<IProcessUtils>(),
            cloudStorage,
            Substitute.For<ILogger<CloudStoragesLogic>>(),
            bookParserManager,
            this.booksLogic,
            Substitute.For<IDynamicSettingsManager>(),
            this.notificationsLogic);
    }

    /// <summary>
    /// Deletes the cloud directory after each test.
    /// </summary>
    [TearDown]
    public void TearDown() => Directory.Delete(this.cloudDirectory, true);

    /// <summary>
    /// Tests that failed imports are listed newest first, paginated and without the path on the server.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetFailedImports_ReturnsPagesNewestFirst()
    {
        // Setup
        await this.AddFailedImport("old.epub", "first");
        await this.AddFailedImport(Path.Combine("Fantasy", "Series", "middle.epub"), $"Could not read {this.cloudDirectory}");
        await this.AddFailedImport("new.epub", "third");

        // Execute
        var firstPage = await this.testee.GetFailedImports(this.storage.Id, 1, 2);
        var secondPage = await this.testee.GetFailedImports(this.storage.Id, 2, 2);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(firstPage!.TotalCount, Is.EqualTo(3));
            Assert.That(firstPage.Items.Select(x => x.FileName), Is.EqualTo(["new.epub", "middle.epub"]));
            Assert.That(firstPage.Items.Select(x => x.Folder), Is.EqualTo(["/", "/Fantasy/Series"]));
            Assert.That(firstPage.Items[1].ErrorMessage, Does.Not.Contain(this.cloudDirectory));
            Assert.That(firstPage.Items[0].FileSizeBytes, Is.EqualTo("new.epub".Length));
            Assert.That(firstPage.Items[0].FailedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
            Assert.That(secondPage!.Items.Select(x => x.FileName), Is.EqualTo(["old.epub"]));
        });
    }

    /// <summary>
    /// Tests that failed imports are found by their folder, name and error, but not by the path of the cloud directory.
    /// </summary>
    /// <param name="filter">The filter.</param>
    /// <param name="expected">The expected files.</param>
    /// <returns>A task.</returns>
    [TestCase("DUNE", "dune.epub")]
    [TestCase("herbert", "dune.epub")]
    [TestCase("scifi/herbert corrupt", "dune.epub")]
    [TestCase("herbert missing", "")]
    [TestCase("100%", "100%_real.epub")]
    [TestCase("%_r", "100%_real.epub")]
    [TestCase("e_p", "")]
    [TestCase("CLOUD_DIRECTORY", "")]
    [TestCase(" ", "100%_real.epub,dune.epub")]
    public async Task GetFailedImports_FiltersFiles(string filter, string expected)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(expected);

        // Setup
        await this.AddFailedImport(Path.Combine("SciFi", "Herbert", "dune.epub"), $"Corrupt {this.cloudDirectory}");
        await this.AddFailedImport("100%_real.epub", "Missing");
        filter = filter.Replace("CLOUD_DIRECTORY", Path.GetFileName(this.cloudDirectory), StringComparison.Ordinal);

        // Execute
        var result = await this.testee.GetFailedImports(this.storage.Id, 1, 15, filter: filter);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(string.Join(',', result!.Items.Select(x => x.FileName)), Is.EqualTo(expected));
            Assert.That(result.TotalCount, Is.EqualTo(result.Items.Count));
        });
    }

    /// <summary>
    /// Tests that a path outside of the cloud directory is never exposed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetFailedImports_HidesPathsOutsideOfCloudDirectory()
    {
        // Setup
        var fileInfo = new FileInfoDTO
        {
            FilePath = Path.Combine(Path.GetTempPath(), "secret", "book.epub"),
            MimeType = "mimetype",
            Sha256 = "hash",
        };
        await this.testee.AddCloudFileImportFail(this.storage, fileInfo, "error");

        // Execute
        var result = await this.testee.GetFailedImports(this.storage.Id, 1, 15);

        // Assert
        Assert.That(result!.Items.Select(x => (x.Folder, x.FileName)), Is.EqualTo([("/", "book.epub")]));
    }

    /// <summary>
    /// Tests that the failed imports of an unknown storage are null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetFailedImports_ReturnsNull_WhenStorageNotFound()
        => Assert.That(await this.testee.GetFailedImports(Guid.NewGuid(), 1, 15), Is.Null);

    /// <summary>
    /// Tests that storages contain the number of listed failed imports.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Storages_ContainFailedImportsCount()
    {
        // Setup
        await this.AddFailedImport("a.epub");
        var ignoredId = await this.AddFailedImport("b.epub");
        await this.testee.IgnoreFailedImports(this.storage.Id, [ignoredId]);

        // Execute
        var single = await this.testee.GetStorage(this.storage.Id);
        var list = await this.testee.ListCloudStorages(CloudTypeDTO.OneDrive);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(single!.FailedImportsCount, Is.EqualTo(1));
            Assert.That(list.Single(x => x.Id == this.storage.Id).FailedImportsCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Tests that files are listed when the book already exists, and not imported by every scan.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scan_ListsExistingBooksOnce()
    {
        // Setup
        this.WriteFile("existing.epub");
        this.ImportReturns(DuplicateError);

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        Assert.That(await this.ListedErrors(), Is.EqualTo([DuplicateError]));
        await this.booksLogic.Received(1).ImportBookAsync(Arg.Any<IFormFile>());
        Assert.That(this.notificationsLogic.ReceivedCalls(), Is.Empty);
    }

    /// <summary>
    /// Tests that another format of an imported file is ignored, but other files of the same book are listed.
    /// </summary>
    /// <param name="importedFile">The file that is already imported.</param>
    /// <param name="reason">The reason why the new file could not be imported.</param>
    /// <param name="isIgnored">Whether the new file is ignored.</param>
    /// <returns>A task.</returns>
    [TestCase("Series/book.pdf", ImportErrorReasonDTO.DifferentFile, true)]
    [TestCase("Series/BOOK.pdf", ImportErrorReasonDTO.DifferentFile, true)]
    [TestCase("Series/book.pdf", ImportErrorReasonDTO.MultipleBooks, false)]
    [TestCase("Series/other.pdf", ImportErrorReasonDTO.DifferentFile, false)]
    [TestCase("Other/book.pdf", ImportErrorReasonDTO.DifferentFile, false)]
    public async Task Scan_IgnoresOtherFormats(string importedFile, ImportErrorReasonDTO reason, bool isIgnored)
    {
        // Setup
        this.WriteFile(importedFile);
        this.WriteFile("Series/book.epub");
        this.booksLogic.BookFileExists(Arg.Is<IFormFile>(x => x.FileName == Path.GetFileName(importedFile))).Returns(true);
        this.booksLogic.ImportBookAsync(Arg.Any<IFormFile>())
            .Returns(new ImportResultDTO { Errors = [DuplicateError], ErrorReason = reason, ImportedBooks = [] });

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        var listed = await this.testee.GetFailedImports(this.storage.Id, 1, 15);
        var ignored = await this.testee.GetFailedImports(this.storage.Id, 1, 15, ignored: true);
        Assert.Multiple(() =>
        {
            Assert.That(ignored!.Items.Select(x => x.FileName), Is.EqualTo(isIgnored ? ["book.epub"] : Array.Empty<string>()));
            Assert.That(listed!.TotalCount, Is.EqualTo(isIgnored ? 0 : 1));
        });
    }

    /// <summary>
    /// Tests that ignored files are neither listed, imported nor deleted.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Ignore_KeepsFileAndSkipsItInScans()
    {
        // Setup
        var id = await this.AddFailedImport("ignored.epub");

        // Execute
        await this.testee.IgnoreFailedImports(this.storage.Id, [id]);
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        var errors = await this.ListedErrors();
        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(File.Exists(Path.Combine(this.cloudDirectory, "ignored.epub")), Is.True);
        });
        await this.booksLogic.DidNotReceive().ImportBookAsync(Arg.Any<IFormFile>());
    }

    /// <summary>
    /// Tests that failed imports are only ignored in their own storage.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Ignore_SkipsOtherStorages()
    {
        // Setup
        var id = await this.AddFailedImport("a.epub", "error");

        // Execute
        await this.testee.IgnoreFailedImports(Guid.NewGuid(), [id]);

        // Assert
        Assert.That(await this.ListedErrors(), Is.EqualTo(["error"]));
    }

    /// <summary>
    /// Tests that an ignored file is still skipped after it was moved.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scan_SkipsIgnoredFile_WhenMoved()
    {
        // Setup
        var id = await this.AddFailedImport("before.epub");
        await this.testee.IgnoreFailedImports(this.storage.Id, [id]);
        File.Move(Path.Combine(this.cloudDirectory, "before.epub"), Path.Combine(this.cloudDirectory, "after.epub"));

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        await this.booksLogic.DidNotReceive().ImportBookAsync(Arg.Any<IFormFile>());
    }

    /// <summary>
    /// Tests that successful files disappear after a retry, and others stay with the new error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Retry_RemovesSuccessfulAndUpdatesFailedFiles()
    {
        // Setup
        var successId = await this.AddFailedImport("success.epub", "old");
        var errorId = await this.AddFailedImport("error.epub", "old");
        var existingId = await this.AddFailedImport("existing.epub", "old");
        await this.AddFailedImport("untouched.epub", "untouched");

        this.ImportReturns();
        this.booksLogic.ImportBookAsync(Arg.Is<IFormFile>(x => x.FileName == "error.epub")).ThrowsAsync(new InvalidDataException("new error"));
        this.booksLogic.ImportBookAsync(Arg.Is<IFormFile>(x => x.FileName == "existing.epub"))
            .Returns(new ImportResultDTO { Errors = [DuplicateError], ErrorReason = ImportErrorReasonDTO.DifferentFile, ImportedBooks = [] });

        // Execute
        await this.testee.RetryFailedImports(this.storage, [successId, errorId, existingId]);

        // Assert
        Assert.That(await this.ListedErrors(), Is.EqualTo([DuplicateError, "new error", "untouched"]));

        var failedImports = await this.testee.GetFailedImports(this.storage.Id, 1, 15);
        Assert.That(
            failedImports!.Items.Select(x => x.Reason),
            Is.EqualTo([ImportErrorReasonDTO.DifferentFile, ImportErrorReasonDTO.Other, ImportErrorReasonDTO.Other]));
        await this.AssertNoUnusedFileInfos();
    }

    /// <summary>
    /// Tests that the reason of a failed import is saved by a scan, and reset when a retry fails with another error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ScanAndRetry_UpdateReason()
    {
        // Setup
        this.WriteFile("existing.epub");
        this.booksLogic.ImportBookAsync(Arg.Any<IFormFile>())
            .Returns(new ImportResultDTO { Errors = [DuplicateError], ErrorReason = ImportErrorReasonDTO.MultipleBooks });

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);
        var scanned = (await this.testee.GetFailedImports(this.storage.Id, 1, 15))!.Items.Single();

        this.booksLogic.ImportBookAsync(Arg.Any<IFormFile>()).ThrowsAsync(new InvalidDataException("corrupt"));
        await this.testee.RetryFailedImports(this.storage, [scanned.Id]);
        var retried = (await this.testee.GetFailedImports(this.storage.Id, 1, 15))!.Items.Single();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(scanned.Reason, Is.EqualTo(ImportErrorReasonDTO.MultipleBooks));
            Assert.That(retried.Reason, Is.EqualTo(ImportErrorReasonDTO.Other));
        });
    }

    /// <summary>
    /// Tests that books are linked to the storage of their file, when it is imported, retried or already imported.
    /// </summary>
    /// <param name="alreadyImported">Whether the file was imported before.</param>
    /// <param name="retry">Whether the file is imported by a retry.</param>
    /// <returns>A task.</returns>
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task ScanAndRetry_LinkBooksToStorage(bool alreadyImported, bool retry)
    {
        // Setup
        var content = "cloud".Unique();
        this.WriteFile("book.epub", content);
        var path = Path.Combine(this.cloudDirectory, "book.epub");
        var checksum = path.ToFile().Checksum();
        var bookLocationId = await this.AddLocation(checksum);
        var otherLocationId = await this.AddLocation("other".Unique());

        // Execute
        if (retry)
        {
            this.ImportReturns(DuplicateError);
            await this.testee.ScanStorageForBooks(this.storage);
            Assert.That(await this.LinkedStorage(bookLocationId), Is.Null);
        }

        this.ImportReturns();
        this.booksLogic.BookFileExists(Arg.Any<IFormFile>()).Returns(alreadyImported);
        if (retry)
        {
            var failedImport = (await this.testee.GetFailedImports(this.storage.Id, 1, 15))!.Items.Single();
            await this.testee.RetryFailedImports(this.storage, [failedImport.Id]);
        }
        else
        {
            await this.testee.ScanStorageForBooks(this.storage);
        }

        // Assert
        var linkedStorage = await this.LinkedStorage(bookLocationId);
        var otherStorage = await this.LinkedStorage(otherLocationId);
        Assert.Multiple(() =>
        {
            Assert.That(linkedStorage, Is.EqualTo(this.storage.Id));
            Assert.That(otherStorage, Is.Null);
        });

        // the book is kept without the link when the storage is deleted
        await this.testee.DeleteCloudStorage(this.storage.Id);
        Assert.That(await this.LinkedStorage(bookLocationId), Is.Null);
    }

    /// <summary>
    /// Tests that files are skipped, if they are ignored while the retry is waiting.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Retry_SkipsIgnoredFiles()
    {
        // Setup
        var id = await this.AddFailedImport("ignored.epub");
        await this.testee.IgnoreFailedImports(this.storage.Id, [id]);

        // Execute
        await this.testee.RetryFailedImports(this.storage, [id]);

        // Assert
        await this.booksLogic.DidNotReceive().ImportBookAsync(Arg.Any<IFormFile>());
    }

    /// <summary>
    /// Tests that ignored files are listed separately, and are listed again after a retry.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RetryTask_RestoresIgnoredFiles()
    {
        // Setup
        var id = await this.AddFailedImport("ignored.epub");
        await this.AddFailedImport("other.epub");
        await this.testee.IgnoreFailedImports(this.storage.Id, [id]);
        var scheduler = Substitute.For<IScheduler>();
        this.schedulerFactory.GetScheduler().Returns(scheduler);

        // Execute
        var ignoredBefore = await this.testee.GetFailedImports(this.storage.Id, 1, 15, ignored: true);
        await this.testee.RetryFailedImportsTask(this.storage.Id, [id]);
        var ignoredAfter = await this.testee.GetFailedImports(this.storage.Id, 1, 15, ignored: true);
        var listed = await this.testee.GetFailedImports(this.storage.Id, 1, 15);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(ignoredBefore!.Items.Select(x => x.Id), Is.EqualTo([id]));
            Assert.That(ignoredBefore!.TotalCount, Is.EqualTo(1));
            Assert.That(ignoredAfter!.TotalCount, Is.Zero);
            Assert.That(listed!.Items.Select(x => x.Id), Does.Contain(id));
        });
    }

    /// <summary>
    /// Tests that a retry is executed as a task, and fails for unknown storages.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RetryTask_SchedulesJob()
    {
        // Setup
        var id = Guid.NewGuid();
        var scheduler = Substitute.For<IScheduler>();
        this.schedulerFactory.GetScheduler().Returns(scheduler);

        // Execute
        await this.testee.RetryFailedImportsTask(this.storage.Id, [id]);

        // Assert
        await scheduler.Received(1).ScheduleJob(
            Arg.Is<IJobDetail>(x => x.JobDataMap.GetString("FailedImportIds") == id.ToString()),
            Arg.Any<ITrigger>(),
            Arg.Any<ScheduleJobOptions>(),
            Arg.Any<CancellationToken>());
        await Assert.ThrowsAsync<InvalidOperationException>(() => this.testee.RetryFailedImportsTask(Guid.NewGuid(), [id]));
    }

    /// <summary>
    /// Tests that deleted files disappear from the list.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scan_RemovesDeletedFiles()
    {
        // Setup
        await this.AddFailedImport("deleted.epub");
        File.Delete(Path.Combine(this.cloudDirectory, "deleted.epub"));

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        Assert.That(await this.ListedErrors(), Is.Empty);
        await this.AssertNoUnusedFileInfos();
    }

    /// <summary>
    /// Tests that missing files are kept, while the storage is downloaded again.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scan_KeepsMissingFiles_WhenNotDownloaded()
    {
        // Setup
        await this.AddFailedImport("missing.epub", "error");
        File.Delete(Path.Combine(this.cloudDirectory, "missing.epub"));
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            await context.CloudStorages
                .Where(x => x.Id == this.storage.Id)
                .ExecuteUpdateAsync(x => x.SetProperty(s => s.IsDownloaded, false));
        }

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        Assert.That(await this.ListedErrors(), Is.EqualTo(["error"]));
    }

    /// <summary>
    /// Tests that changed files are imported again, even when they are ignored.
    /// </summary>
    /// <param name="isIgnored">Whether the file is ignored.</param>
    /// <returns>A task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task Scan_ImportsChangedFiles(bool isIgnored)
    {
        // Setup
        var id = await this.AddFailedImport("changed.epub", "old");
        if (isIgnored)
        {
            await this.testee.IgnoreFailedImports(this.storage.Id, [id]);
        }

        this.WriteFile("changed.epub", "fixed content");
        this.ImportReturns();

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        await this.booksLogic.Received(1).ImportBookAsync(Arg.Any<IFormFile>());
        Assert.That(await this.ListedErrors(), Is.Empty);
        await this.AssertNoUnusedFileInfos();
    }

    /// <summary>
    /// Tests that a changed file is only listed with its new error.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Scan_ReplacesError_WhenChangedFileFailsAgain()
    {
        // Setup
        await this.AddFailedImport("changed.epub", "old");
        this.WriteFile("changed.epub", "still broken");
        this.booksLogic.ImportBookAsync(Arg.Any<IFormFile>()).ThrowsAsync(new InvalidDataException("new"));

        // Execute
        await this.testee.ScanStorageForBooks(this.storage);

        // Assert
        Assert.That(await this.ListedErrors(), Is.EqualTo(["new"]));
    }

    /// <summary>
    /// Tests that deleting a storage leaves no file infos, whose files would be deleted by the database cleanup.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteCloudStorage_DeletesFailedImports()
    {
        // Setup
        await this.AddFailedImport("a.epub");
        var scheduler = Substitute.For<IScheduler>();
        this.schedulerFactory.GetScheduler().Returns(scheduler);

        // Execute
        await this.testee.DeleteCloudStorage(this.storage.Id);

        // Assert
        await this.AssertNoUnusedFileInfos();
    }

    private void WriteFile(string path, string? content = null)
    {
        var fullPath = Path.Combine(this.cloudDirectory, path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content ?? path);
    }

    private void ImportReturns(params string[] errors) =>
        this.booksLogic.ImportBookAsync(Arg.Any<IFormFile>())
            .Returns(new ImportResultDTO { Errors = [.. errors], ImportedBooks = [] });

    private async Task<Guid> AddLocation(string checksum)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);
        var location = new LocationModel
        {
            Type = LocationType.KapitelShelf,
            FileInfo = new FileInfoModel { FilePath = "book".Unique(), MimeType = "application/epub+zip", Sha256 = checksum },
        };
        context.Locations.Add(location);
        await context.SaveChangesAsync();
        return location.Id;
    }

    private async Task<Guid?> LinkedStorage(Guid locationId)
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);
        return (await context.Locations.AsNoTracking().SingleAsync(x => x.Id == locationId)).CloudStorageId;
    }

    private async Task<Guid> AddFailedImport(string path, string error = "error")
    {
        this.WriteFile(path);

        var fullPath = Path.Combine(this.cloudDirectory, path);
        await this.testee.AddCloudFileImportFail(this.storage, fullPath.ToFile().ToFileInfo(fullPath), error);

        using var context = new KapitelShelfDBContext(this.dbOptions);
        return await context.FailedCloudFileImports
            .Where(x => x.StorageId == this.storage.Id && x.FileInfo.FilePath == fullPath)
            .Select(x => x.Id)
            .SingleAsync();
    }

    private async Task<List<string>> ListedErrors()
    {
        var failedImports = await this.testee.GetFailedImports(this.storage.Id, 1, 15);
        return failedImports!.Items.Select(x => x.ErrorMessage).ToList();
    }

    private async Task AssertNoUnusedFileInfos()
    {
        using var context = new KapitelShelfDBContext(this.dbOptions);
        var unused = await context.FileInfos
            .Where(x => x.FilePath.StartsWith(this.cloudDirectory) && !context.FailedCloudFileImports.Any(f => f.FileInfoId == x.Id))
            .CountAsync();
        Assert.That(unused, Is.Zero);
    }
}
