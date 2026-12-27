// <copyright file="UsersLogicTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using KapitelShelf.Api.DTOs.User;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Mappings;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.User;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests.Logic;

/// <summary>
/// Unit tests for the UsersLogic class.
/// </summary>
[TestFixture]
public class UsersLogicTests
{
    private PostgreSqlContainer postgres;
    private DbContextOptions<KapitelShelfDBContext> dbOptions;
    private IDbContextFactory<KapitelShelfDBContext> dbContextFactory;
    private Mapper mapper;
    private UsersLogic testee;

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
    /// Sets up a new test database and fakes before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        this.dbOptions = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), x => x.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            await context.Database.MigrateAsync();
        }

        this.dbContextFactory = Substitute.For<IDbContextFactory<KapitelShelfDBContext>>();
        this.dbContextFactory.CreateDbContextAsync(Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new KapitelShelfDBContext(this.dbOptions)));

        this.mapper = Testhelper.CreateMapper();
        this.testee = new UsersLogic(this.dbContextFactory, this.mapper);
    }

    /// <summary>
    /// Tests GetUsersAsync returns all users.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetUsersAsync_ReturnsAllUsers()
    {
        // Setup
        var user1 = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user1".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var user2 = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user2".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.AddRange(user1, user2);
            await context.SaveChangesAsync();
        }

        // Execute
        var users = await this.testee.GetUsersAsync();

        // Assert
        Assert.That(users, Is.Not.Null);
        Assert.That(users, Has.Count.GreaterThanOrEqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(users.Any(u => u.Username == user1.Username), Is.True);
            Assert.That(users.Any(u => u.Username == user2.Username), Is.True);
        });
    }

    /// <summary>
    /// Tests GetUserByIdAsync returns user when found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetUserByIdAsync_ReturnsUser_WhenFound()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "founduser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetUserByIdAsync(user.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Username, Is.EqualTo(user.Username));
    }

    /// <summary>
    /// Tests GetUserByIdAsync returns null when not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetUserByIdAsync_ReturnsNull_WhenNotFound()
    {
        // Execute
        var result = await this.testee.GetUserByIdAsync(Guid.NewGuid());

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests CreateUserAsync creates and returns user.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateUserAsync_CreatesAndReturnsUser()
    {
        // Setup
        var createDto = new CreateUserDTO
        {
            Username = "newuser".Unique(),
            Image = ProfileImageTypeDTO.MonsieurRead,
            Color = "#33ffff",
        };

        // Execute
        var result = await this.testee.CreateUserAsync(createDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Username, Is.EqualTo(createDto.Username));
        using var context = new KapitelShelfDBContext(this.dbOptions);
        Assert.That(context.Profiles.Any(u => u.Username == createDto.Username), Is.True);
    }

    /// <summary>
    /// Tests CreateUserAsync returns null if input is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CreateUserAsync_ReturnsNull_IfInputNull()
    {
        // Execute
        var result = await this.testee.CreateUserAsync(null!);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests UpdateUserAsync updates and returns user.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateUserAsync_UpdatesAndReturnsUser()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "beforeupdate".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            await context.SaveChangesAsync();
        }

        var updatedDto = new UserDTO
        {
            Id = user.Id,
            Username = "afterupdate".Unique(),
            Image = ProfileImageTypeDTO.MonsieurRead,
            Color = "#33ffff",
        };

        // Execute
        var result = await this.testee.UpdateUserAsync(user.Id, updatedDto);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Username, Is.EqualTo(updatedDto.Username));
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Profiles.Single(u => u.Id == user.Id).Username, Is.EqualTo(updatedDto.Username));
        }
    }

    /// <summary>
    /// Tests UpdateUserAsync returns null if user not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateUserAsync_ReturnsNull_IfUserNotFound()
    {
        // Setup
        var updatedDto = new UserDTO
        {
            Id = Guid.NewGuid(),
            Username = "notfound".Unique(),
            Image = ProfileImageTypeDTO.MonsieurRead,
            Color = "#33ffff",
        };

        // Execute
        var result = await this.testee.UpdateUserAsync(updatedDto.Id, updatedDto);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests UpdateUserAsync returns null if input is null.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateUserAsync_ReturnsNull_IfInputNull()
    {
        // Setup
        var id = Guid.NewGuid();

        // Execute
        var result = await this.testee.UpdateUserAsync(id, null!);

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests DeleteUserAsync removes user and returns DTO.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteUserAsync_RemovesUserAndReturnsDto()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "deleteuser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.DeleteUserAsync(user.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Username, Is.EqualTo(user.Username));
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            Assert.That(context.Profiles.FirstOrDefault(u => u.Id == user.Id), Is.Null);
        }
    }

    /// <summary>
    /// Tests DeleteUserAsync returns null if user not found.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteUserAsync_ReturnsNull_IfUserNotFound()
    {
        // Execute
        var result = await this.testee.DeleteUserAsync(Guid.NewGuid());

        // Assert
        Assert.That(result, Is.Null);
    }

    /// <summary>
    /// Tests GetLastVisitedBooksAsync returns paginated, ordered results.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLastVisitedBooksAsync_ReturnsPaginatedOrderedBooks()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "visiteduser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#abcdef",
        };

        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series 1".Unique(),
        };

        var book1 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book 1",
            Description = "Desc",
            Authors =
            [
                new BookAuthorModel
                {
                    Author = new AuthorModel
                    {
                        FirstName = "John",
                        LastName = "Doe",
                    },
                },
            ],
            Series = series,
        };

        var book2 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book 2",
            Description = "Desc",
            Authors =
            [
                new BookAuthorModel
                {
                    Author = new AuthorModel
                    {
                        FirstName = "Jane",
                        LastName = "Smith",
                    },
                },
            ],
            Series = series,
        };

        var visit1 = new VisitedBooksModel
        {
            UserId = user.Id,
            BookId = book1.Id,
            VisitedAt = DateTime.UtcNow.AddMinutes(-10),
            Book = book1,
        };

        var visit2 = new VisitedBooksModel
        {
            UserId = user.Id,
            BookId = book2.Id,
            VisitedAt = DateTime.UtcNow.AddMinutes(-5),
            Book = book2,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.AddRange(book1, book2);
            context.VisitedBooks.AddRange(visit1, visit2);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetLastVisitedBooksAsync(user.Id, page: 1, pageSize: 10);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Has.Count.EqualTo(2));
            Assert.That(result.TotalCount, Is.EqualTo(2));
        });
        Assert.Multiple(() =>
        {
            Assert.That(result.Items[0].Title, Is.EqualTo("Book 2")); // newest first
            Assert.That(result.Items[1].Title, Is.EqualTo("Book 1"));
        });
    }

    /// <summary>
    /// Tests GetLastReadBooksAsync filters by user and returns paginated books ordered by last read time.
    /// </summary>
    /// <param name="page">The requested page.</param>
    /// <param name="pageSize">The requested page size.</param>
    /// <param name="expectedTitles">The expected titles in order, separated by commas.</param>
    /// <returns>A task.</returns>
    [TestCase(1, 10, "Book 3,Book 2,Book 1")]
    [TestCase(1, 2, "Book 3,Book 2")]
    [TestCase(2, 2, "Book 1")]
    [TestCase(3, 2, "")]
    public async Task GetLastReadBooksAsync_ReturnsPaginatedOrderedBooksForUser(int page, int pageSize, string expectedTitles)
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "LastReadUser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var otherUser = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "OtherLastReadUser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var series = new SeriesModel { Id = Guid.NewGuid(), Name = "LastReadSeries".Unique() };
        var book1 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book 1",
            Description = "Description",
            Series = series,
        };
        var book2 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book 2",
            Description = "Description",
            Series = series,
        };
        var book3 = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book 3",
            Description = "Description",
            Series = series,
        };
        var otherBook = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Other Book",
            Description = "Description",
            Series = series,
        };
        var now = DateTime.UtcNow;

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.AddRange(user, otherUser);
            context.Books.AddRange(book1, book2, book3, otherBook);
            context.ReadingBooks.AddRange(
                new ReadingBooksModel { BookId = book1.Id, UserId = user.Id, LastReadAt = now.AddMinutes(-15) },
                new ReadingBooksModel { BookId = book3.Id, UserId = user.Id, LastReadAt = now.AddMinutes(-5) },
                new ReadingBooksModel { BookId = book2.Id, UserId = user.Id, LastReadAt = now.AddMinutes(-10) },
                new ReadingBooksModel { BookId = otherBook.Id, UserId = otherUser.Id, LastReadAt = now });
            context.VisitedBooks.Add(new VisitedBooksModel { BookId = otherBook.Id, UserId = user.Id, VisitedAt = now });
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetLastReadBooksAsync(user.Id, page, pageSize);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.TotalCount, Is.EqualTo(3));
            Assert.That(result.Items.Select(x => x.Title), Is.EqualTo(expectedTitles.Split(',', StringSplitOptions.RemoveEmptyEntries)));
        });
    }

    /// <summary>
    /// Tests GetLastReadBooksAsync returns an empty result when the user has no reading history.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLastReadBooksAsync_ReturnsEmpty_WhenNoReadingBooksExist()
    {
        // Execute
        var result = await this.testee.GetLastReadBooksAsync(Guid.NewGuid(), page: 1, pageSize: 10);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.Zero);
        });
    }

    /// <summary>
    /// Tests GetLastReadBooksAsync includes user metadata with ratings and notes.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLastReadBooksAsync_IncludesUserMetadataWithRating()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "LastReadMetadataUser".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "LastReadMetadataBook".Unique(),
            Description = "Description",
            Series = new SeriesModel { Id = Guid.NewGuid(), Name = "LastReadMetadataSeries".Unique() },
        };
        var readingBook = new ReadingBooksModel
        {
            BookId = book.Id,
            UserId = user.Id,
            LastReadAt = DateTime.UtcNow,
        };
        var userMetadata = new UserBookMetadataModel
        {
            BookId = book.Id,
            UserId = user.Id,
            Rating = 5,
            Notes = "Excellent book!",
            CreatedOn = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Books.Add(book);
            context.ReadingBooks.Add(readingBook);
            context.UserBookMetadata.Add(userMetadata);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetLastReadBooksAsync(user.Id, page: 1, pageSize: 10);

        // Assert
        Assert.That(result.Items, Has.Count.EqualTo(1));
        var returnedBook = result.Items.Single();
        Assert.Multiple(() =>
        {
            Assert.That(returnedBook.Id, Is.EqualTo(book.Id));
            Assert.That(returnedBook.UserMetadata, Has.Count.EqualTo(1));
        });
        var metadata = returnedBook.UserMetadata.Single();
        Assert.Multiple(() =>
        {
            Assert.That(metadata.UserId, Is.EqualTo(user.Id));
            Assert.That(metadata.Rating, Is.EqualTo(5));
            Assert.That(metadata.Notes, Is.EqualTo("Excellent book!"));
            Assert.That(metadata.User, Is.Not.Null);
            Assert.That(metadata.User!.Username, Is.EqualTo(user.Username));
        });
    }

    /// <summary>
    /// Tests GetSettingsByUserIdAsync returns user settings.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetSettingsByUserIdAsync_ReturnsSettings()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_with_settings".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var settings = new List<UserSettingModel>
        {
            new() { Key = "test1", Value = "abc", Type = UserSettingValueType.TString, UserId = user.Id },
            new() { Key = "test2", Value = "123", Type = UserSettingValueType.TInteger, UserId = user.Id },
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.UserSettings.AddRange(settings);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetSettingsByUserIdAsync(user.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result.Any(x => x.Key == "test1" && x.Value == "abc"), Is.True);
            Assert.That(result.Any(x => x.Key == "test2" && x.Value == "123"), Is.True);
        });
    }

    /// <summary>
    /// Tests UpdateSettingAsync adds a new setting.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateSettingAsync_AddsNewSetting()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_add_setting".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            await context.SaveChangesAsync();
        }

        var setting = new UserSettingDTO
        {
            Key = "test_add",
            Value = "true",
            Type = UserSettingValueTypeDTO.TBoolean,
        };

        // Execute
        await this.testee.UpdateSettingAsync(user.Id, setting);

        // Assert
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.UserSettings.FirstOrDefaultAsync(s => s.UserId == user.Id && s.Key == "test_add");
        Assert.That(saved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Value, Is.EqualTo("true"));
            Assert.That(saved.Type, Is.EqualTo(UserSettingValueType.TBoolean));
        });
    }

    /// <summary>
    /// Tests UpdateSettingAsync updates an existing setting.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task UpdateSettingAsync_UpdatesExistingSetting()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_update_settings".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };
        var settings = new List<UserSettingModel>
        {
            new() { Key = "test_update", Value = "false", Type = UserSettingValueType.TBoolean, UserId = user.Id },
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.UserSettings.AddRange(settings);
            await context.SaveChangesAsync();
        }

        var updatedSetting = new UserSettingDTO
        {
            Key = "test_update",
            Value = "true",
            Type = UserSettingValueTypeDTO.TBoolean,
        };

        // Execute
        await this.testee.UpdateSettingAsync(user.Id, updatedSetting);

        // Assert
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.UserSettings.FirstOrDefaultAsync(s => s.UserId == user.Id && s.Key == "test_update");
        Assert.That(saved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Value, Is.EqualTo("true"));
            Assert.That(saved.Type, Is.EqualTo(UserSettingValueType.TBoolean));
        });
    }

    /// <summary>
    /// Tests GetLastVisitedBooksAsync returns books with UserMetadata and rating included.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetLastVisitedBooksAsync_IncludesUserMetadataWithRating()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_visited".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_Visited".Unique(),
        };

        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book_Visited".Unique(),
            Description = "Description",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        var visitedBook = new VisitedBooksModel
        {
            BookId = book.Id,
            UserId = user.Id,
            VisitedAt = DateTime.UtcNow,
        };

        var userMetadata = new UserBookMetadataModel
        {
            BookId = book.Id,
            UserId = user.Id,
            Book = book,
            User = user,
            Rating = 5,
            Notes = "Excellent book!",
            CreatedOn = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.Add(book);
            context.VisitedBooks.Add(visitedBook);
            context.UserBookMetadata.Add(userMetadata);
            await context.SaveChangesAsync();
        }

        // Execute
        var result = await this.testee.GetLastVisitedBooksAsync(user.Id, page: 1, pageSize: 10);

        // Assert
        Assert.That(result.Items, Has.Count.GreaterThanOrEqualTo(1));
        var returnedBook = result.Items.FirstOrDefault(x => x.Id == book.Id);
        Assert.That(returnedBook, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(returnedBook!.UserMetadata, Is.Not.Null);
            Assert.That(returnedBook.UserMetadata, Has.Count.GreaterThanOrEqualTo(1));
            var metadata = returnedBook.UserMetadata.FirstOrDefault(x => x.UserId == user.Id);
            Assert.That(metadata, Is.Not.Null);
            Assert.That(metadata!.Rating, Is.EqualTo(5));
            Assert.That(metadata.Notes, Is.EqualTo("Excellent book!"));
        });
    }

    /// <summary>
    /// Tests AddOrUpdateBookMetadata adds new book metadata.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddOrUpdateBookMetadata_AddsNewMetadata()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_add_metadata".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book_Add_Metadata".Unique(),
            Description = "Description",
            Series = new SeriesModel { Id = Guid.NewGuid(), Name = "Series".Unique() },
            UpdatedAt = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(book.Series);
            context.Books.Add(book);
            await context.SaveChangesAsync();
        }

        var metadata = new CreateOrUpdateUserBookMetadataDTO
        {
            Rating = 4,
            Notes = "Initial rating",
        };

        // Execute
        await this.testee.AddOrUpdateBookMetadata(book.Id, user.Id, metadata);

        // Assert
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.UserBookMetadata
            .FirstOrDefaultAsync(x => x.UserId == user.Id && x.BookId == book.Id);
        Assert.That(saved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Rating, Is.EqualTo(4));
            Assert.That(saved.Notes, Is.EqualTo("Initial rating"));
        });
    }

    /// <summary>
    /// Tests AddOrUpdateBookMetadata updates existing book metadata.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddOrUpdateBookMetadata_UpdatesExistingMetadata()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_update_metadata".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_Update".Unique(),
        };

        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book_Update_Metadata".Unique(),
            Description = "Description",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        var existingMetadata = new UserBookMetadataModel
        {
            BookId = book.Id,
            UserId = user.Id,
            Rating = 2,
            Notes = "Initially poor",
            CreatedOn = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.Add(book);
            context.UserBookMetadata.Add(existingMetadata);
            await context.SaveChangesAsync();
        }

        var updatedMetadata = new CreateOrUpdateUserBookMetadataDTO
        {
            Rating = 5,
            Notes = "Now it's great!",
        };

        // Execute
        await this.testee.AddOrUpdateBookMetadata(book.Id, user.Id, updatedMetadata);

        // Assert
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var saved = await context2.UserBookMetadata
            .FirstOrDefaultAsync(x => x.UserId == user.Id && x.BookId == book.Id);
        Assert.That(saved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(saved!.Rating, Is.EqualTo(5));
            Assert.That(saved.Notes, Is.EqualTo("Now it's great!"));

            // CreatedOn should be updated
            Assert.That(saved.CreatedOn, Is.GreaterThan(existingMetadata.CreatedOn));
        });
    }

    /// <summary>
    /// Tests DeleteBookMetadata removes existing book metadata.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteBookMetadata_DeletesExistingMetadata()
    {
        // Setup
        var user = new UserModel
        {
            Id = Guid.NewGuid(),
            Username = "user_delete_metadata".Unique(),
            Image = ProfileImageType.MonsieurRead,
            Color = "#33ffff",
        };

        var series = new SeriesModel
        {
            Id = Guid.NewGuid(),
            Name = "Series_Delete".Unique(),
        };

        var book = new BookModel
        {
            Id = Guid.NewGuid(),
            Title = "Book_Delete_Metadata".Unique(),
            Description = "Description",
            Series = series,
            UpdatedAt = DateTime.UtcNow,
        };

        var metadata = new UserBookMetadataModel
        {
            BookId = book.Id,
            UserId = user.Id,
            Rating = 3,
            Notes = "To be deleted",
            CreatedOn = DateTime.UtcNow,
        };

        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            context.Profiles.Add(user);
            context.Series.Add(series);
            context.Books.Add(book);
            context.UserBookMetadata.Add(metadata);
            await context.SaveChangesAsync();
        }

        // Verify metadata exists
        using (var context = new KapitelShelfDBContext(this.dbOptions))
        {
            var existing = await context.UserBookMetadata
                .FirstOrDefaultAsync(x => x.UserId == user.Id && x.BookId == book.Id);
            Assert.That(existing, Is.Not.Null);
        }

        // Execute
        await this.testee.DeleteBookMetadata(book.Id, user.Id);

        // Assert
        using var context2 = new KapitelShelfDBContext(this.dbOptions);
        var deleted = await context2.UserBookMetadata
            .FirstOrDefaultAsync(x => x.UserId == user.Id && x.BookId == book.Id);
        Assert.That(deleted, Is.Null);
    }

    /// <summary>
    /// Tests DeleteBookMetadata handles non-existent metadata gracefully.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteBookMetadata_HandlesNonExistentMetadata()
    {
        // Setup
        var bookId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Execute - should not throw
        Assert.DoesNotThrowAsync(async () =>
            await this.testee.DeleteBookMetadata(bookId, userId));
    }
}
