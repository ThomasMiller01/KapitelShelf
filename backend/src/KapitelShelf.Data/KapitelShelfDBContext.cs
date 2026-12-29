// <copyright file="KapitelShelfDBContext.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using AppAny.Quartz.EntityFrameworkCore.Migrations;
using AppAny.Quartz.EntityFrameworkCore.Migrations.PostgreSQL;
using KapitelShelf.Data.Extensions;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.AccessTokens;
using KapitelShelf.Data.Models.CloudStorage;
using KapitelShelf.Data.Models.Internal;
using KapitelShelf.Data.Models.Notifications;
using KapitelShelf.Data.Models.Shelves;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Models.Watchlists;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KapitelShelf.Data;

/// <summary>
/// The KapiteShelf db context.
/// </summary>
/// <param name="options">The db context options.</param>
public class KapitelShelfDBContext(DbContextOptions<KapitelShelfDBContext> options) : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    /// <summary>
    /// Gets the books table.
    /// </summary>
    public DbSet<BookModel> Books => Set<BookModel>();

    /// <summary>
    /// Gets the fileinfos table.
    /// </summary>
    public DbSet<FileInfoModel> FileInfos => Set<FileInfoModel>();

    /// <summary>
    /// Gets the series table.
    /// </summary>
    public DbSet<SeriesModel> Series => Set<SeriesModel>();

    /// <summary>
    /// Gets the authors table.
    /// </summary>
    public DbSet<AuthorModel> Authors => Set<AuthorModel>();

    /// <summary>
    /// Gets the locations table.
    /// </summary>
    public DbSet<LocationModel> Locations => Set<LocationModel>();

    /// <summary>
    /// Gets the tags table.
    /// </summary>
    public DbSet<TagModel> Tags => Set<TagModel>();

    /// <summary>
    /// Gets the bookauthors table.
    /// </summary>
    public DbSet<BookAuthorModel> BookAuthors => Set<BookAuthorModel>();

    /// <summary>
    /// Gets the booktags table.
    /// </summary>
    public DbSet<BookTagModel> BookTags => Set<BookTagModel>();

    /// <summary>
    /// Gets the categories table.
    /// </summary>
    public DbSet<CategoryModel> Categories => Set<CategoryModel>();

    /// <summary>
    /// Gets the bookcategories table.
    /// </summary>
    public DbSet<BookCategoryModel> BookCategories => Set<BookCategoryModel>();

    /// <summary>
    /// Gets the users table.
    /// </summary>
    public DbSet<UserModel> Profiles => Set<UserModel>();

    /// <summary>
    /// Gets the user settings table.
    /// </summary>
    public DbSet<UserSettingModel> UserSettings => Set<UserSettingModel>();

    /// <summary>
    /// Gets the user book metadata table.
    /// </summary>
    public DbSet<UserBookMetadataModel> UserBookMetadata => Set<UserBookMetadataModel>();

    /// <summary>
    /// Gets the visited books table.
    /// </summary>
    public DbSet<VisitedBooksModel> VisitedBooks => Set<VisitedBooksModel>();

    /// <summary>
    /// Gets the library series table.
    /// </summary>
    public DbSet<LibrarySeriesModel> LibrarySeries => Set<LibrarySeriesModel>();

    /// <summary>
    /// Gets the reading books table.
    /// </summary>
    public DbSet<ReadingBooksModel> ReadingBooks => Set<ReadingBooksModel>();

    /// <summary>
    /// Gets the visited books table.
    /// </summary>
    public DbSet<CloudConfigurationModel> CloudConfiguration => Set<CloudConfigurationModel>();

    /// <summary>
    /// Gets the visited books table.
    /// </summary>
    public DbSet<CloudStorageModel> CloudStorages => Set<CloudStorageModel>();

    /// <summary>
    /// Gets the cloud storage profiles table.
    /// </summary>
    public DbSet<CloudStorageProfileModel> CloudStorageProfiles => Set<CloudStorageProfileModel>();

    /// <summary>
    /// Gets the cloud storage series table.
    /// </summary>
    public DbSet<CloudStorageSeriesModel> CloudStorageSeries => Set<CloudStorageSeriesModel>();

    /// <summary>
    /// Gets the failed cloud file imports table.
    /// </summary>
    public DbSet<FailedCloudFileImportModel> FailedCloudFileImports => Set<FailedCloudFileImportModel>();

    /// <summary>
    /// Gets the book search view.
    /// </summary>
    public DbSet<BookSearchView> BookSearchView => Set<BookSearchView>();

    /// <summary>
    /// Gets the settings table.
    /// </summary>
    public DbSet<SettingsModel> Settings => Set<SettingsModel>();

    /// <summary>
    /// Gets the series watchlist table.
    /// </summary>
    public DbSet<WatchlistModel> Watchlist => Set<WatchlistModel>();

    /// <summary>
    /// Gets the series watchlist results table.
    /// </summary>
    public DbSet<WatchlistResultModel> WatchlistResults => Set<WatchlistResultModel>();

    /// <summary>
    /// Gets the notifications table.
    /// </summary>
    public DbSet<NotificationModel> Notifications => Set<NotificationModel>();

    /// <summary>
    /// Gets the shelves table.
    /// </summary>
    public DbSet<ShelfModel> Shelves => Set<ShelfModel>();

    /// <summary>
    /// Gets the shelf series table.
    /// </summary>
    public DbSet<ShelfSeriesModel> ShelfSeries => Set<ShelfSeriesModel>();

    /// <summary>
    /// Gets the shelf members table.
    /// </summary>
    public DbSet<ShelfMemberModel> ShelfMembers => Set<ShelfMemberModel>();

    /// <summary>
    /// Gets the access tokens table.
    /// </summary>
    public DbSet<AccessTokenModel> AccessTokens => Set<AccessTokenModel>();

    /// <summary>
    /// On model creating.
    /// </summary>
    /// <param name="builder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.OnModelCreating(builder);

        // Authentication and Authorization
        builder.Entity<AdminSetupModel>()
            .ToTable("AdminSetup")
            .HasData(new AdminSetupModel { Id = 1 });

        builder.Entity<IdentityRole<Guid>>()
            .HasData(
                new { Id = new Guid("902aacb8-3868-45e8-9466-606ac6d5aa9a"), Name = AccountRoles.Admin, NormalizedName = "ADMIN" },
                new { Id = new Guid("c2762329-313c-46c7-bbe7-977be52fa95d"), Name = AccountRoles.User, NormalizedName = "USER" });

        builder.Entity<AccessTokenModel>()
            .HasIndex(x => new { x.TokenHash })
            .IsUnique();

        builder.Entity<AccessTokenModel>()
            .HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AccessTokenModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Books
        builder.Entity<BookModel>()
            .HasOne(x => x.Series)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        // Book Search View
        builder.Entity<BookSearchView>()
            .HasNoKey()
            .ToView("BookSearchView")

            .HasOne(x => x.BookModel)
            .WithMany()
            .HasForeignKey(x => x.Id)
            .HasPrincipalKey(x => x.Id);

        builder.Entity<BookSearchView>()
            .HasKey(x => x.Id);

        // Categories
        builder.Entity<BookCategoryModel>()
            .HasKey(x => new { x.BookId, x.CategoryId });

        builder.Entity<BookCategoryModel>()
            .HasOne(x => x.Book)
            .WithMany(x => x.Categories)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BookCategoryModel>()
            .HasOne(x => x.Category)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CategoryModel>()
            .HasIndex(x => new { x.Name })
            .IsUnique();

        // Tags
        builder.Entity<BookTagModel>()
            .HasKey(x => new { x.BookId, x.TagId });

        builder.Entity<BookTagModel>()
            .HasOne(x => x.Book)
            .WithMany(x => x.Tags)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BookTagModel>()
            .HasOne(x => x.Tag)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TagModel>()
            .HasIndex(x => new { x.Name })
            .IsUnique();

        // Users
        builder.Entity<UserSettingModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<UserSettingModel>()
            .HasIndex(x => new { x.UserId, x.Key })
            .IsUnique();

        builder.Entity<UserBookMetadataModel>()
            .HasOne(x => x.Book)
            .WithMany(x => x.UserMetadata)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<UserBookMetadataModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Author
        builder.Entity<BookAuthorModel>()
            .HasKey(x => new { x.BookId, x.AuthorId });

        builder.Entity<BookAuthorModel>()
            .HasOne(x => x.Book)
            .WithMany(x => x.Authors)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BookAuthorModel>()
            .HasOne(x => x.Author)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AuthorModel>()
            .HasIndex(x => new { x.FirstName, x.LastName })
            .IsUnique();

        // Series
        builder.Entity<SeriesModel>()
            .HasIndex(x => new { x.Name })
            .IsUnique();

        // Visited Books
        builder.Entity<VisitedBooksModel>()
            .HasIndex(x => new { x.BookId, x.UserId })
            .IsUnique();

        builder.Entity<VisitedBooksModel>()
            .HasOne(x => x.Book)
            .WithMany()
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        // Library Series
        builder.Entity<LibrarySeriesModel>()
            .HasKey(x => new { x.UserId, x.SeriesId });

        builder.Entity<LibrarySeriesModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<LibrarySeriesModel>()
            .HasOne(x => x.Series)
            .WithMany(x => x.Libraries)
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        // Reading Books
        builder.Entity<ReadingBooksModel>()
            .HasIndex(x => new { x.BookId, x.UserId })
            .IsUnique();

        builder.Entity<ReadingBooksModel>()
            .HasOne(x => x.Book)
            .WithMany()
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        // Cloud Configuration
        builder.Entity<CloudConfigurationModel>()
            .HasIndex(x => new { x.Type })
            .IsUnique();

        // Cloud Storages
        builder.Entity<CloudStorageModel>()
            .HasIndex(x => new { x.Type, x.CloudOwnerEmail })
            .IsUnique();

        builder.Entity<CloudStorageProfileModel>()
            .HasKey(x => new { x.StorageId, x.UserId });

        builder.Entity<CloudStorageProfileModel>()
            .HasOne(x => x.Storage)
            .WithMany()
            .HasForeignKey(x => x.StorageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CloudStorageProfileModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CloudStorageSeriesModel>()
            .HasKey(x => new { x.StorageId, x.SeriesId });

        builder.Entity<CloudStorageSeriesModel>()
            .HasOne(x => x.Storage)
            .WithMany()
            .HasForeignKey(x => x.StorageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CloudStorageSeriesModel>()
            .HasOne(x => x.Series)
            .WithMany()
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        // Locations
        builder.Entity<LocationModel>()
            .HasOne(x => x.CloudStorage)
            .WithMany()
            .HasForeignKey(x => x.CloudStorageId)
            .OnDelete(DeleteBehavior.SetNull);

        // Failed Cloud File Imports
        builder.Entity<FailedCloudFileImportModel>()
            .HasOne(x => x.Storage)
            .WithMany()
            .HasForeignKey(x => x.StorageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FailedCloudFileImportModel>()
            .HasOne(x => x.FileInfo)
            .WithMany()
            .HasForeignKey(x => x.FileInfoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Settings
        builder.Entity<SettingsModel>()
            .HasIndex(x => new { x.Key })
            .IsUnique();

        // Series Watchlist
        builder.Entity<WatchlistModel>()
            .HasKey(x => new { x.SeriesId, x.UserId });

        builder.Entity<WatchlistModel>()
            .HasOne(x => x.Series)
            .WithMany()
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WatchlistModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<WatchlistResultModel>()
            .HasKey(x => new { x.SeriesId, x.Volume });

        builder.Entity<WatchlistResultModel>()
            .HasOne(x => x.Series)
            .WithMany()
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        // Notifications
        builder.Entity<NotificationModel>()
            .HasKey(x => new { x.Id });

        builder.Entity<NotificationModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<NotificationModel>()
            .HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Shelves
        builder.Entity<ShelfModel>()
            .HasIndex(x => new { x.OwnerId, x.Name })
            .IsUnique();

        builder.Entity<ShelfModel>()
            .HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ShelfSeriesModel>()
            .HasKey(x => new { x.ShelfId, x.SeriesId });

        builder.Entity<ShelfSeriesModel>()
            .HasOne(x => x.Shelf)
            .WithMany(x => x.Series)
            .HasForeignKey(x => x.ShelfId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ShelfSeriesModel>()
            .HasOne(x => x.Series)
            .WithMany()
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ShelfMemberModel>()
            .HasKey(x => new { x.ShelfId, x.UserId });

        builder.Entity<ShelfMemberModel>()
            .HasOne(x => x.Shelf)
            .WithMany(x => x.Members)
            .HasForeignKey(x => x.ShelfId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ShelfMemberModel>()
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // register extension methods
        builder.HasDbFunction(() => PgTrgmExtensions.Similarity(default!, default!));

        // background tasks migration for Quartz.NET
        builder.AddQuartz(builder => builder.UsePostgreSql());
    }
}
