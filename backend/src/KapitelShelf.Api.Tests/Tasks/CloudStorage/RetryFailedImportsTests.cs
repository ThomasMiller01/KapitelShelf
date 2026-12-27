// <copyright file="RetryFailedImportsTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.Book;
using KapitelShelf.Api.DTOs.CloudStorage;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Logic.Interfaces.CloudStorages;
using KapitelShelf.Api.Tasks;
using KapitelShelf.Api.Tasks.CloudStorage;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Quartz;

namespace KapitelShelf.Api.Tests.Tasks.CloudStorage;

/// <summary>
/// Unit tests for RetryFailedImports.
/// </summary>
[TestFixture]
public class RetryFailedImportsTests
{
    private ICloudStoragesLogic logic;
    private RetryFailedImports testee;

    /// <summary>
    /// Sets up testee and dependencies.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        this.logic = Substitute.For<ICloudStoragesLogic>();
        this.testee = new RetryFailedImports(
            Substitute.For<ITaskRuntimeDataStore>(),
            Substitute.For<ILogger<TaskBase>>(),
            Substitute.For<INotificationsLogic>(),
            this.logic);
    }

    /// <summary>
    /// Tests ExecuteTask retries all given failed imports.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExecuteTask_RetriesFailedImports()
    {
        // Setup
        var storage = new CloudStorageDTO { Id = Guid.NewGuid() };
        var ids = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        this.logic.GetStorage(storage.Id).Returns(storage);
        this.testee.StorageId = storage.Id;
        this.testee.FailedImportIds = string.Join(',', ids);
        this.testee.DuplicateHandling = nameof(DuplicateHandlingDTO.ReplaceFile);

        // Execute
        await this.testee.ExecuteTask(Substitute.For<IJobExecutionContext>());

        // Assert
        await this.logic.Received(1).RetryFailedImports(storage, Arg.Is<List<Guid>>(x => x.SequenceEqual(ids)), Arg.Any<Action<int, int>>(), DuplicateHandlingDTO.ReplaceFile);
    }

    /// <summary>
    /// Tests ExecuteTask does nothing if the storage was deleted.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExecuteTask_Returns_IfStorageNotFound()
    {
        // Setup
        this.logic.GetStorage(Arg.Any<Guid>()).Returns((CloudStorageDTO?)null);

        // Execute
        await this.testee.ExecuteTask(Substitute.For<IJobExecutionContext>());

        // Assert
        await this.logic.DidNotReceiveWithAnyArgs().RetryFailedImports(default!, default!);
    }
}
