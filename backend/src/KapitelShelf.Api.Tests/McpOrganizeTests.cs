// <copyright file="McpOrganizeTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mcp.Tools;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Shelves;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace KapitelShelf.Api.Tests;

/// <summary>
/// Exercises the MCP tools that change data against the real application and PostgreSQL.
/// </summary>
[TestFixture]
public class McpOrganizeTests : McpTestBase
{
    private static readonly string[] WriteTools = ["edit_books", "rename_item", "merge_items", "create_shelf", "edit_shelf", "edit_shelf_series"];

    private static readonly string[] Names = ["name"];

    private static readonly string[] ComparedProperties = ["succeeded", "failed", "created", "removedSeries"];

    private Guid otherProfileId;
    private McpClient client = null!;

    /// <summary>
    /// Connects a client with read and write access.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task Connect()
    {
        await this.AllowDeletesAsync(false);
        this.client = await this.ConnectAsync(await this.CreateTokenAsync());
    }

    /// <summary>
    /// Disconnects the client.
    /// </summary>
    /// <returns>A task.</returns>
    [TearDown]
    public async Task Disconnect() => await this.client.DisposeAsync();

    /// <summary>
    /// Verifies that a read-only token neither shows nor allows the tools that change data.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ReadOnlyToken_CannotChangeAnything()
    {
        var book = await this.AddBookAsync();
        await using var readOnly = await this.ConnectAsync(await this.CreateTokenAsync(scope: AccessTokenScopeDTO.ReadOnly));

        var visible = (await readOnly.ListToolsAsync()).Select(x => x.Name).ToList();
        var all = await this.client.ListToolsAsync();
        Assert.Multiple(() =>
        {
            Assert.That(visible, Does.Contain("search_books").And.Contain("find_duplicates"));
            Assert.That(visible.Intersect(WriteTools), Is.Empty);
            Assert.That(all.Where(x => x.ProtocolTool.Annotations?.ReadOnlyHint != true).Select(x => x.Name), Is.EquivalentTo(WriteTools));
        });

        foreach (var tool in WriteTools)
        {
            Assert.That(await CallWithErrorAsync(readOnly, tool, []), Does.Contain("read-only"), tool);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await CallWithErrorAsync(readOnly, "edit_books", Edits(new { bookIds = new[] { book.Id }, addTags = Names })), Does.Contain("read-only"));
            Assert.That((await this.LoadBookAsync(book.Id)).Tags, Has.Count.EqualTo(1));
        }
    }

    /// <summary>
    /// Verifies that only the given fields change, and existing tags are kept.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_OnlyChangesGivenFields()
    {
        var before = await this.AddBookAsync();
        var tag = "LitRPG".Unique();

        var result = await this.EditAsync(new { bookIds = new[] { before.Id }, addTags = new[] { tag } });

        var after = await this.LoadBookAsync(before.Id);
        Assert.Multiple(() =>
        {
            Assert.That(result.GetProperty("succeeded")[0].GetProperty("changes")[0].GetString(), Is.EqualTo($"tag: +{tag}"));
            Assert.That(Strings(result, "created"), Is.EqualTo(new[] { $"tag: {tag}" }));
            Assert.That(after.Tags.Select(x => x.Tag.Name), Is.EquivalentTo(new[] { before.Tags.Single().Tag.Name, tag }));
            Assert.That(after.Categories.Single().CategoryId, Is.EqualTo(before.Categories.Single().CategoryId));
            Assert.That(after.Authors.Single().AuthorId, Is.EqualTo(before.Authors.Single().AuthorId));
            Assert.That(after.SeriesId, Is.EqualTo(before.SeriesId));
            Assert.That(after.Title, Is.EqualTo(before.Title));
            Assert.That(after.Description, Is.EqualTo(before.Description));
            Assert.That(after.ReleaseDate, Is.EqualTo(before.ReleaseDate));
            Assert.That(after.PageNumber, Is.EqualTo(before.PageNumber));
            Assert.That(after.IsPageNumberEstimated, Is.True);
            Assert.That(after.SeriesNumber, Is.EqualTo(before.SeriesNumber));
            Assert.That(after.Cover!.Id, Is.EqualTo(before.Cover!.Id));
            Assert.That(after.Location!.Id, Is.EqualTo(before.Location!.Id));
            Assert.That(after.Location.FileInfo!.Id, Is.EqualTo(before.Location.FileInfo!.Id));
        });
    }

    /// <summary>
    /// Verifies that all fields of a book can be edited.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_ChangesAllFields()
    {
        var book = await this.AddBookAsync();
        var title = "New title".Unique();
        var author = $"Anne {"Writer".Unique()}";
        var category = "Category".Unique();

        await this.EditAsync(new
        {
            bookIds = new[] { book.Id },
            title,
            description = "New description",
            releaseDate = "2020-02-29",
            pageCount = 123,
            seriesNumber = 7,
            authors = new[] { author, FullName(book) },
            addCategories = new[] { category },
            removeCategories = new[] { book.Categories.Single().Category.Name.ToUpperInvariant() },
            removeTags = new[] { book.Tags.Single().Tag.Name },
        });

        var after = await this.LoadBookAsync(book.Id);
        var shown = await CallAsync(this.client, "get_book", new() { ["bookId"] = book.Id });
        Assert.Multiple(() =>
        {
            Assert.That(after.Title, Is.EqualTo(title));
            Assert.That(after.Description, Is.EqualTo("New description"));
            Assert.That(shown.GetProperty("book").GetProperty("releaseDate").GetString(), Is.EqualTo("2020-02-29"));
            Assert.That(after.PageNumber, Is.EqualTo(123));
            Assert.That(after.IsPageNumberEstimated, Is.False);
            Assert.That(after.SeriesNumber, Is.EqualTo(7));
            Assert.That(Strings(shown.GetProperty("book"), "authors"), Is.EqualTo(new[] { author, FullName(book) }));
            Assert.That(after.Authors.Any(x => x.AuthorId == book.Authors.Single().AuthorId), Is.True);
            Assert.That(after.Categories.Select(x => x.Category.Name), Is.EqualTo(new[] { category }));
            Assert.That(after.Tags, Is.Empty);
        });
    }

    /// <summary>
    /// Verifies that one call can change many books, and different books in different ways.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_ChangesManyBooks()
    {
        var books = await this.AddBooksAsync(OrganizeTools.MaxItems);
        var tag = "bulk".Unique();

        var result = await this.EditAsync(
            new { bookIds = books.Take(60).ToArray(), addTags = new[] { tag } },
            new { bookIds = books.Skip(60).ToArray(), addTags = new[] { tag.ToUpperInvariant() }, addCategories = new[] { tag } });

        await using var database = await this.CreateDatabaseAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.GetProperty("succeeded").GetArrayLength(), Is.EqualTo(OrganizeTools.MaxItems));
            Assert.That(result.GetProperty("failed").GetArrayLength(), Is.Zero);
            Assert.That(Strings(result, "created"), Is.EqualTo(new[] { $"tag: {tag}", $"category: {tag}" }));
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await database.BookTags.CountAsync(x => x.Tag.Name == tag), Is.EqualTo(OrganizeTools.MaxItems));
            Assert.That(await database.BookCategories.CountAsync(x => x.Category.Name == tag), Is.EqualTo(40));
        }

        var again = await this.EditAsync(new { bookIds = books, addTags = new[] { tag } });
        Assert.That(again.GetProperty("succeeded").EnumerateArray().All(x => x.GetProperty("changes").GetArrayLength() == 0), Is.True);
    }

    /// <summary>
    /// Verifies that failed books are reported, and do not affect the others.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_ReportsFailures()
    {
        var first = await this.AddBookAsync();
        var second = await this.AddBookAsync();
        var unknown = Guid.NewGuid().ToString();

        var result = await this.EditAsync(
            new { bookIds = new[] { unknown, "abc" }, addTags = new[] { "never".Unique() } },
            new { bookIds = new[] { first.Id }, title = second.Title.ToUpperInvariant(), pageCount = 1 },
            new { bookIds = new[] { second.Id }, pageCount = 2 });

        var failed = result.GetProperty("failed").EnumerateArray().ToList();
        Assert.Multiple(() =>
        {
            Assert.That(failed.Select(x => x.GetProperty("id").GetString()), Is.EqualTo(new[] { unknown, "abc", first.Id.ToString() }));
            Assert.That(failed[0].GetProperty("error").GetString(), Does.Contain("no book"));
            Assert.That(failed[2].GetProperty("error").GetString(), Does.Contain("already has the title"));
            Assert.That(result.GetProperty("succeeded")[0].GetProperty("id").GetGuid(), Is.EqualTo(second.Id));
            Assert.That(Strings(result, "created"), Is.Empty);
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.LoadBookAsync(first.Id)).PageNumber, Is.EqualTo(first.PageNumber));
            Assert.That((await this.LoadBookAsync(second.Id)).PageNumber, Is.EqualTo(2));
        }
    }

    /// <summary>
    /// Verifies that a preview shows the same as the real edit, but saves nothing.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_Preview_SavesNothing()
    {
        var book = await this.AddBookAsync();
        var name = "Preview".Unique();
        var edit = new { bookIds = new[] { book.Id }, addTags = new[] { name }, seriesName = name, authors = new[] { name }, title = name };

        var preview = await this.EditAsync(true, edit);

        var unchanged = await this.LoadBookAsync(book.Id);
        await using (var database = await this.CreateDatabaseAsync())
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await database.Tags.AnyAsync(x => x.Name == name), Is.False);
                Assert.That(await database.Series.AnyAsync(x => x.Name == name), Is.False);
            }
        }

        var result = await this.EditAsync(edit);
        Assert.Multiple(() =>
        {
            Assert.That(unchanged.Title, Is.EqualTo(book.Title));
            Assert.That(unchanged.UpdatedAt, Is.EqualTo(book.UpdatedAt));
            Assert.That(unchanged.SeriesId, Is.EqualTo(book.SeriesId));
            Assert.That(preview.GetProperty("preview").GetBoolean(), Is.True);
            Assert.That(result.GetProperty("preview").GetBoolean(), Is.False);
            foreach (var property in ComparedProperties)
            {
                Assert.That(preview.GetProperty(property).GetRawText(), Is.EqualTo(result.GetProperty(property).GetRawText()), property);
            }
        });
    }

    /// <summary>
    /// Verifies that books stay in the libraries when they move to another series, and that empty series are reported.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_MovesBooksToSeries()
    {
        var book = await this.AddBookAsync();
        var target = await this.AddBookAsync(inLibrary: false);

        var result = await this.EditAsync(new { bookIds = new[] { book.Id }, seriesName = target.Series!.Name.ToUpperInvariant() });

        await using var database = await this.CreateDatabaseAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Strings(result, "removedSeries"), Is.EqualTo(new[] { book.Series!.Name }));
            Assert.That((await this.LoadBookAsync(book.Id)).SeriesId, Is.EqualTo(target.SeriesId));
            Assert.That(await database.Series.AnyAsync(x => x.Id == book.SeriesId), Is.False);
            Assert.That(await database.LibrarySeries.AnyAsync(x => x.SeriesId == target.SeriesId && x.UserId == this.ProfileId), Is.True);
        }
    }

    /// <summary>
    /// Verifies that invalid edits are explained, and nothing is saved.
    /// </summary>
    /// <param name="edit">The invalid part of the edit.</param>
    /// <param name="expected">The expected message.</param>
    /// <returns>A task.</returns>
    [TestCase("""{"title":" "}""", "'edits[1].title' must not be empty")]
    [TestCase("""{"addTags":[""]}""", "'edits[1].addTags' must not be empty")]
    [TestCase("""{"authors":[]}""", "'edits[1].authors' must contain at least one")]
    [TestCase("""{"pageCount":0}""", "'edits[1].pageCount' at least 1")]
    [TestCase("""{"addTags":["a"],"removeTags":["A"]}""", "adds and removes the same name")]
    [TestCase("""{"tags":["a"]}""", "The arguments are not valid")]
    [TestCase("""{"releaseDate":"soon"}""", "The arguments are not valid")]
    [TestCase("""{"bookIds":[]}""", "'edits[1].bookIds' must contain")]
    [TestCase("""{"bookIds":["a","b"],"title":"Same"}""", "can only be set for a single book")]
    public async Task EditBooks_ExplainsInvalidEdits(string edit, string expected)
    {
        var book = await this.AddBookAsync();
        var invalid = JsonSerializer.Deserialize<Dictionary<string, object>>(edit)!;
        invalid.TryAdd("bookIds", new[] { book.Id });

        var message = await CallWithErrorAsync(this.client, "edit_books", Edits(new { bookIds = new[] { book.Id }, pageCount = 999 }, invalid));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(message, Does.Contain(expected).And.Not.Contain("KapitelShelf."));
            Assert.That((await this.LoadBookAsync(book.Id)).PageNumber, Is.EqualTo(book.PageNumber));
        }
    }

    /// <summary>
    /// Verifies the maximum number of books per call.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EditBooks_LimitsBooks()
    {
        var ids = Enumerable.Range(0, OrganizeTools.MaxItems).Select(_ => Guid.NewGuid()).ToArray();

        var message = await CallWithErrorAsync(this.client, "edit_books", Edits(new { bookIds = ids, addTags = Names }, new { bookIds = ids.Take(1), addTags = Names }));

        Assert.That(message, Does.Contain("between 1 and 100").And.Contain("101"));
    }

    /// <summary>
    /// Verifies that everything can be renamed, but not to a name that exists.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>A task.</returns>
    [TestCase("Series")]
    [TestCase("Author")]
    [TestCase("Category")]
    [TestCase("Tag")]
    public async Task RenameItem_Renames(string type)
    {
        var (id, oldName) = GetItem(await this.AddBookAsync(), type);
        var (otherId, otherName) = GetItem(await this.AddBookAsync(), type);
        var newName = $"New {"Name".Unique()}";

        var conflict = await CallWithErrorAsync(this.client, "rename_item", new() { ["type"] = type, ["id"] = id, ["newName"] = otherName.ToUpperInvariant() });
        var result = await CallAsync(this.client, "rename_item", new() { ["type"] = type, ["id"] = id, ["newName"] = newName });
        var unchanged = await CallAsync(this.client, "rename_item", new() { ["type"] = type, ["id"] = id, ["newName"] = newName });
        var upper = await CallAsync(this.client, "rename_item", new() { ["type"] = type, ["id"] = id, ["newName"] = newName.ToUpperInvariant() });

        Assert.Multiple(() =>
        {
            Assert.That(conflict, Does.Contain(otherId.ToString()).And.Contain("merge_items"));
            Assert.That(result.GetProperty("oldName").GetString(), Is.EqualTo(oldName));
            Assert.That(result.GetProperty("totalBooks").GetInt32(), Is.EqualTo(1));
            Assert.That(unchanged.GetProperty("oldName").GetString(), Is.EqualTo(newName));
            Assert.That(upper.GetProperty("oldName").GetString(), Is.EqualTo(newName));
        });
        await using var database = await this.CreateDatabaseAsync();
        if (type == "Series")
        {
            Assert.That((await database.Series.SingleAsync(x => x.Id == id)).Rating, Is.EqualTo(8));
        }
    }

    /// <summary>
    /// Verifies that merges keep all books, even if a book has both items, and that a preview saves nothing.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>A task.</returns>
    [TestCase("Series")]
    [TestCase("Author")]
    [TestCase("Category")]
    [TestCase("Tag")]
    public async Task MergeItems_Merges(string type)
    {
        var first = await this.AddBookAsync();
        var second = await this.AddBookAsync();
        var third = await this.AddBookAsync();
        var (targetId, targetName) = GetItem(first, type);
        var sources = new[] { GetItem(second, type), GetItem(third, type) };
        if (type != "Series")
        {
            // the second book has all of them
            await this.EditAsync(new
            {
                bookIds = new[] { second.Id },
                authors = new[] { FullName(second), FullName(third), FullName(first) },
                addTags = new[] { first.Tags.Single().Tag.Name, third.Tags.Single().Tag.Name },
                addCategories = new[] { first.Categories.Single().Category.Name, third.Categories.Single().Category.Name },
            });
        }

        var arguments = new Dictionary<string, object?> { ["type"] = type, ["targetId"] = targetId, ["sourceIds"] = sources.Select(x => x.Id).ToArray() };
        var preview = await CallAsync(this.client, "merge_items", new(arguments) { ["preview"] = true });
        var unchanged = GetItem(await this.LoadBookAsync(third.Id), type);
        var result = await CallAsync(this.client, "merge_items", arguments);

        Assert.Multiple(() =>
        {
            Assert.That(unchanged, Is.EqualTo(sources[1]));
            Assert.That(preview.GetProperty("preview").GetBoolean(), Is.True);
            Assert.That(preview.GetProperty("target").GetRawText(), Is.EqualTo(result.GetProperty("target").GetRawText()));
            Assert.That(result.GetProperty("target").GetProperty("name").GetString(), Is.EqualTo(targetName));
            Assert.That(result.GetProperty("target").GetProperty("totalBooks").GetInt32(), Is.EqualTo(3));
            Assert.That(result.GetProperty("removed").GetArrayLength(), Is.EqualTo(2));
            Assert.That(result.GetProperty("changedBooks").GetInt32(), Is.EqualTo(2));
            Assert.That(Strings(result, "exampleTitles"), Is.EquivalentTo(new[] { second.Title, third.Title }));
        });
        foreach (var book in new[] { first, second, third })
        {
            // has exactly one item
            Assert.That(GetItem(await this.LoadBookAsync(book.Id), type), Is.EqualTo((targetId, targetName)));
        }

        Assert.That(await CallWithErrorAsync(this.client, "merge_items", arguments), Does.Contain(sources[0].Id.ToString()).And.Contain("Nothing was changed"));
    }

    /// <summary>
    /// Verifies that the target of a merge can never be removed.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MergeItems_KeepsTarget_WhenItIsAlsoASource()
    {
        var target = await this.AddBookAsync();
        var source = await this.AddBookAsync();

        var message = await CallWithErrorAsync(this.client, "merge_items", new() { ["type"] = "Series", ["targetId"] = target.SeriesId, ["sourceIds"] = new[] { source.SeriesId, target.SeriesId } });
        Assert.That(message, Does.Contain("must not contain the targetId"));

        // the other apis use the logic directly
        var services = this.Factory.Services;
        await services.GetRequiredService<ISeriesLogic>().MergeSeries(target.SeriesId, [source.SeriesId, target.SeriesId]);
        await services.GetRequiredService<ITagsLogic>().MergeTags(GetItem(target, "Tag").Id, [GetItem(source, "Tag").Id, GetItem(target, "Tag").Id]);
        await services.GetRequiredService<ICategoriesLogic>().MergeCategories(GetItem(target, "Category").Id, [GetItem(source, "Category").Id, GetItem(target, "Category").Id]);

        foreach (var id in new[] { target.Id, source.Id })
        {
            var book = await this.LoadBookAsync(id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(book.SeriesId, Is.EqualTo(target.SeriesId));
                Assert.That(GetItem(book, "Tag"), Is.EqualTo(GetItem(target, "Tag")));
                Assert.That(GetItem(book, "Category"), Is.EqualTo(GetItem(target, "Category")));
            }
        }
    }

    /// <summary>
    /// Verifies that similar names are found.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="first">The first name.</param>
    /// <param name="second">The second name.</param>
    /// <param name="expected">Whether they are possible duplicates.</param>
    /// <returns>A task.</returns>
    [TestCase("Tag", "Lit RPG", "lit-rpg", true)]
    [TestCase("Category", "Action & Adventure", "action and adventure", true)]
    [TestCase("Series", "Les Misérables", "Les Miserables", true)]
    [TestCase("Author", "Ursula K. Le Guin", "Le Guin, Ursula K", true)]
    [TestCase("Author", "Stephen King", "Stephen Kingsley", false)]
    public async Task FindDuplicates_FindsSimilarNames(string type, string first, string second, bool expected)
    {
        var suffix = $" {Guid.NewGuid():N}";
        foreach (var name in new[] { first + suffix, second + suffix })
        {
            var book = await this.AddBookAsync();
            await CallAsync(this.client, "rename_item", new() { ["type"] = type, ["id"] = GetItem(book, type).Id, ["newName"] = name });
        }

        var result = await CallAsync(this.client, "find_duplicates", new() { ["type"] = type, ["pageSize"] = 100 });

        var found = result.GetProperty("items").EnumerateArray()
            .Any(x => x.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).Intersect([first + suffix, second + suffix]).Count() == 2);
        Assert.That(found, Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that shelves can be created, renamed and filled.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Shelves_CanBeOrganized()
    {
        var first = await this.AddBookAsync();
        var second = await this.AddBookAsync();
        var unknown = Guid.NewGuid();
        var name = "LitRPG".Unique();

        var shelf = await CallAsync(this.client, "create_shelf", new() { ["name"] = name, ["description"] = "Levels" });
        var shelfId = shelf.GetProperty("id").GetGuid();
        var duplicate = await CallWithErrorAsync(this.client, "create_shelf", new() { ["name"] = name });

        var add = new Dictionary<string, object?> { ["shelfId"] = shelfId, ["addSeriesIds"] = new[] { second.SeriesId, unknown, first.SeriesId } };
        var preview = await CallAsync(this.client, "edit_shelf_series", new(add) { ["preview"] = true });
        var empty = await CallAsync(this.client, "list_shelf_series", new() { ["shelfId"] = shelfId });
        var added = await CallAsync(this.client, "edit_shelf_series", add);
        var filled = await CallAsync(this.client, "list_shelf_series", new() { ["shelfId"] = shelfId });
        var removed = await CallAsync(this.client, "edit_shelf_series", new() { ["shelfId"] = shelfId, ["addSeriesIds"] = new[] { first.SeriesId }, ["removeSeriesIds"] = new[] { second.SeriesId } });
        var remaining = await CallAsync(this.client, "list_shelf_series", new() { ["shelfId"] = shelfId });
        var renamed = await CallAsync(this.client, "edit_shelf", new() { ["shelfId"] = shelfId, ["name"] = $"{name} 2" });

        Assert.Multiple(() =>
        {
            Assert.That(duplicate, Does.Contain("already has a shelf"));
            Assert.That(Strings(preview, "added"), Is.EqualTo(new[] { second.Series!.Name, first.Series!.Name }));
            Assert.That(GetNames(empty), Is.Empty);
            Assert.That(added.GetProperty("failed")[0].GetProperty("id").GetGuid(), Is.EqualTo(unknown));
            Assert.That(GetNames(filled), Is.EqualTo(new[] { second.Series!.Name, first.Series!.Name }));
            Assert.That(Strings(removed, "removed"), Is.EqualTo(new[] { second.Series!.Name }));
            Assert.That(Strings(removed, "unchanged"), Is.EqualTo(new[] { first.Series!.Name }));
            Assert.That(GetNames(remaining), Is.EqualTo(new[] { first.Series!.Name }));
            Assert.That(renamed.GetProperty("name").GetString(), Is.EqualTo($"{name} 2"));
            Assert.That(renamed.GetProperty("description").GetString(), Is.EqualTo("Levels"));
        });
    }

    /// <summary>
    /// Verifies that members can fill a shared shelf but not rename it, and that private shelves are not accessible.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Shelves_RespectOwner()
    {
        var book = await this.AddBookAsync();
        var shared = new ShelfModel { Name = "Shared".Unique(), OwnerId = this.otherProfileId, Members = [new ShelfMemberModel { UserId = this.ProfileId }] };
        var hidden = new ShelfModel { Name = "Private".Unique(), OwnerId = this.otherProfileId };
        await using (var database = await this.CreateDatabaseAsync())
        {
            database.Shelves.AddRange(shared, hidden);
            await database.SaveChangesAsync();
        }

        var added = await CallAsync(this.client, "edit_shelf_series", new() { ["shelfId"] = shared.Id, ["addSeriesIds"] = new[] { book.SeriesId } });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Strings(added, "added"), Has.Count.EqualTo(1));
            Assert.That(await CallWithErrorAsync(this.client, "edit_shelf", new() { ["shelfId"] = shared.Id, ["name"] = "Mine" }), Does.Contain("Only the owner 'other'"));
            Assert.That(await CallWithErrorAsync(this.client, "edit_shelf", new() { ["shelfId"] = hidden.Id, ["name"] = "Mine" }), Does.Contain("There is no shelf"));
            Assert.That(await CallWithErrorAsync(this.client, "edit_shelf_series", new() { ["shelfId"] = hidden.Id, ["addSeriesIds"] = new[] { book.SeriesId } }), Does.Contain("There is no shelf"));
        }
    }

    /// <summary>
    /// Verifies that nothing can be deleted until an administrator allows it, and that a read-only token never can.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteItems_IsOffByDefault()
    {
        var book = await this.AddBookAsync();
        var arguments = Delete("Book", book.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.client.ListToolsAsync()).Select(x => x.Name), Does.Not.Contain("delete_items"));
            Assert.That(await CallWithErrorAsync(this.client, "delete_items", arguments), Does.Contain("An administrator can allow it"));
        }

        await this.AllowDeletesAsync(true);
        await using var readOnly = await this.ConnectAsync(await this.CreateTokenAsync(scope: AccessTokenScopeDTO.ReadOnly));
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.client.ListToolsAsync()).Select(x => x.Name), Does.Contain("delete_items"));
            Assert.That((await readOnly.ListToolsAsync()).Select(x => x.Name), Does.Not.Contain("delete_items"));
            Assert.That(await CallWithErrorAsync(readOnly, "delete_items", arguments), Does.Contain("read-only"));
        }

        // turning it off again also applies to a deletion that waits for its confirmation
        var code = (await CallAsync(this.client, "delete_items", arguments)).GetProperty("confirmationCode").GetString();
        await this.AllowDeletesAsync(false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await CallWithErrorAsync(this.client, "delete_items", new(arguments) { ["confirmationCode"] = code }), Does.Contain("An administrator can allow it"));
            Assert.That((await this.LoadBookAsync(book.Id)).Id, Is.EqualTo(book.Id));
        }
    }

    /// <summary>
    /// Verifies that only administrators can allow deletes.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteItems_CanOnlyBeAllowedByAdmin()
    {
        var username = "user".Unique();
        await AssertStatusAsync(this.Admin.PostAsJsonAsync("/accounts", new CreateAccountDTO { Username = username, Password = Password, Role = AccountRoles.User }), HttpStatusCode.NoContent);
        using var user = this.CreateClient();
        await LoginAsync(user, username);
        var settings = this.Factory.Services.GetRequiredService<IDynamicSettingsManager>();
        var setting = await settings.GetAsync<bool>(StaticConstants.DynamicSettingMcpAllowDeletes);

        await AssertStatusAsync(user.PutAsJsonAsync($"/settings/{setting.Id}", true), HttpStatusCode.Forbidden);
        Assert.That((await settings.GetAsync<bool>(setting.Key)).Value, Is.False);

        await AssertStatusAsync(this.Admin.PutAsJsonAsync($"/settings/{setting.Id}", true), HttpStatusCode.NoContent);
        Assert.That((await settings.GetAsync<bool>(setting.Key)).Value, Is.True);
    }

    /// <summary>
    /// Verifies that clients without dialogs need the code of a first call, which only works once and for the same items.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteItems_NeedsCode_WithoutDialog()
    {
        await this.AllowDeletesAsync(true);
        var first = await this.AddBookAsync();
        var second = await this.AddBookAsync();

        var request = await CallAsync(this.client, "delete_items", Delete("Book", first.Id));
        var code = request.GetProperty("confirmationCode").GetString();
        await using var otherToken = await this.ConnectAsync(await this.CreateTokenAsync());
        var wrongToken = await CallAsync(otherToken, "delete_items", Delete("Book", code, first.Id));
        var guessed = await CallAsync(this.client, "delete_items", Delete("Book", "yes", first.Id));
        var otherItems = await CallAsync(this.client, "delete_items", Delete("Book", code, first.Id, second.Id));
        var usedCode = await CallAsync(this.client, "delete_items", Delete("Book", code, first.Id));

        Assert.Multiple(() =>
        {
            Assert.That(Strings(request, "names"), Is.EqualTo(new[] { first.Title }));
            Assert.That(request.GetProperty("deletedBooks").GetInt32(), Is.EqualTo(1));
            foreach (var result in new[] { request, wrongToken, guessed, otherItems, usedCode })
            {
                Assert.That(result.GetProperty("deleted").GetBoolean(), Is.False);
            }
        });
        Assert.That((await this.LoadBookAsync(first.Id)).Id, Is.EqualTo(first.Id));

        var deleted = await CallAsync(this.client, "delete_items", Delete("Book", usedCode.GetProperty("confirmationCode").GetString(), first.Id));
        Assert.That(deleted.GetProperty("deleted").GetBoolean(), Is.True);
        await using var database = await this.CreateDatabaseAsync();
        Assert.That(await database.Books.Where(x => x.Id == first.Id || x.Id == second.Id).Select(x => x.Id).SingleAsync(), Is.EqualTo(second.Id));
    }

    /// <summary>
    /// Verifies that a changed series has to be confirmed again.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeleteItems_AsksAgain_WhenBooksChanged()
    {
        await this.AllowDeletesAsync(true);
        var book = await this.AddBookAsync();
        var other = await this.AddBookAsync();

        var code = (await CallAsync(this.client, "delete_items", Delete("Series", book.SeriesId))).GetProperty("confirmationCode").GetString();
        await this.EditAsync(new { bookIds = new[] { other.Id }, seriesName = book.Series!.Name });
        var result = await CallAsync(this.client, "delete_items", Delete("Series", code, book.SeriesId));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.GetProperty("deleted").GetBoolean(), Is.False);
            Assert.That(result.GetProperty("deletedBooks").GetInt32(), Is.EqualTo(2));
        }
    }

    /// <summary>
    /// Verifies that clients with dialogs ask the user, and that a code cannot replace the answer.
    /// </summary>
    /// <param name="action">The answer of the user.</param>
    /// <param name="confirm">Whether the user confirmed it.</param>
    /// <param name="expected">Whether the book is deleted.</param>
    /// <returns>A task.</returns>
    [TestCase("accept", true, true)]
    [TestCase("accept", false, false)]
    [TestCase("decline", false, false)]
    [TestCase("cancel", false, false)]
    public async Task DeleteItems_AsksUser_WithDialog(string action, bool confirm, bool expected)
    {
        await this.AllowDeletesAsync(true);
        var book = await this.AddBookAsync();
        var questions = new List<string>();
        var token = await this.CreateTokenAsync();
        await using var client = await this.ConnectAsync(token, new McpClientOptions
        {
            Handlers = new McpClientHandlers
            {
                ElicitationHandler = (request, _) =>
                {
                    questions.Add(request!.Message);
                    return ValueTask.FromResult(new ElicitResult
                    {
                        Action = action,
                        Content = new Dictionary<string, JsonElement> { ["confirm"] = JsonSerializer.SerializeToElement(confirm) },
                    });
                },
            },
        });

        // a code from a connection without dialogs does not skip the question
        await using var withoutDialog = await this.ConnectAsync(token);
        var code = (await CallAsync(withoutDialog, "delete_items", Delete("Book", book.Id))).GetProperty("confirmationCode").GetString();
        var result = await CallAsync(client, "delete_items", Delete("Book", code, book.Id));

        await using var database = await this.CreateDatabaseAsync();
        var exists = await database.Books.AnyAsync(x => x.Id == book.Id);
        Assert.Multiple(() =>
        {
            Assert.That(questions.Single(), Does.Contain(book.Title).And.Contain("cannot be undone"));
            Assert.That(result.GetProperty("deleted").GetBoolean(), Is.EqualTo(expected));
            Assert.That(result.TryGetProperty("confirmationCode", out _), Is.False);
            Assert.That(exists, Is.EqualTo(!expected));
        });
    }

    /// <summary>
    /// Verifies what is deleted together with each type, and that books are kept unless they are deleted.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="deletesBook">Whether the book is deleted.</param>
    /// <returns>A task.</returns>
    [TestCase("Series", true)]
    [TestCase("Author", false)]
    [TestCase("Category", false)]
    [TestCase("Tag", false)]
    [TestCase("Shelf", false)]
    public async Task DeleteItems_DeletesEachType(string type, bool deletesBook)
    {
        await this.AllowDeletesAsync(true);
        var book = await this.AddBookAsync();
        var shelf = new ShelfModel { Name = "Shelf".Unique(), OwnerId = this.ProfileId, Series = [new ShelfSeriesModel { SeriesId = book.SeriesId }] };
        var foreignShelf = new ShelfModel { Name = "Shelf".Unique(), OwnerId = this.otherProfileId, Members = [new ShelfMemberModel { UserId = this.ProfileId }] };
        await using (var setup = await this.CreateDatabaseAsync())
        {
            setup.Shelves.AddRange(shelf, foreignShelf);
            await setup.SaveChangesAsync();
        }

        var id = type == "Shelf" ? shelf.Id : GetItem(book, type).Id;
        var code = (await CallAsync(this.client, "delete_items", Delete(type, id))).GetProperty("confirmationCode").GetString();
        var result = await CallAsync(this.client, "delete_items", Delete(type, code, id));

        await using var database = await this.CreateDatabaseAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.GetProperty("deleted").GetBoolean(), Is.True);
            Assert.That(result.GetProperty("deletedBooks").GetInt32(), Is.EqualTo(deletesBook ? 1 : 0));
            Assert.That(await database.Books.AnyAsync(x => x.Id == book.Id), Is.EqualTo(!deletesBook));
            Assert.That(await CallWithErrorAsync(this.client, "delete_items", Delete(type, id)), Does.Contain("Nothing was deleted"));
            Assert.That(await CallWithErrorAsync(this.client, "delete_items", Delete("Shelf", foreignShelf.Id)), Does.Contain("belongs to the user"));
        }
    }

    /// <summary>
    /// Verifies that descriptions are only included on request, and shortened.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SearchBooks_IncludesDescriptions()
    {
        var book = await this.AddBookAsync();
        await this.EditAsync(new { bookIds = new[] { book.Id }, description = new string('a', 2000) });

        var without = await CallAsync(this.client, "search_books", new() { ["author"] = FullName(book) });
        var with = await CallAsync(this.client, "search_books", new() { ["author"] = FullName(book), ["includeDescriptions"] = true });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(without.GetProperty("items")[0].TryGetProperty("description", out _), Is.False);
            Assert.That(with.GetProperty("items")[0].GetProperty("description").GetString(), Has.Length.EqualTo(501));
        }
    }

    /// <summary>
    /// Verifies that a client can categorize thousands of books and put them on a shelf, in the way the instructions describe.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LargeLibrary_CanBeOrganized()
    {
        const int count = 3000;
        var author = $"Prolific {"Writer".Unique()}";
        await this.AddBooksAsync(count, author);
        var category = "Sorted".Unique();
        var search = new Dictionary<string, object?> { ["author"] = author, ["missingMetadata"] = new[] { "Category" }, ["includeDescriptions"] = true, ["pageSize"] = 100 };

        var seriesIds = new List<Guid>();
        var calls = 0;
        var page = await CallAsync(this.client, "search_books", search);
        Assert.That(page.GetProperty("totalCount").GetInt32(), Is.EqualTo(count));
        while (page.GetProperty("totalCount").GetInt32() > 0)
        {
            Assert.That(++calls, Is.LessThanOrEqualTo(count / 100));
            var books = page.GetProperty("items").EnumerateArray().ToList();
            seriesIds.AddRange(books.Select(x => x.GetProperty("seriesId").GetGuid()));
            var result = await this.EditAsync(new { bookIds = books.Select(x => x.GetProperty("id").GetGuid()), addCategories = new[] { category } });
            Assert.That(result.GetProperty("succeeded").GetArrayLength(), Is.EqualTo(100));
            page = await CallAsync(this.client, "search_books", search);
        }

        var shelf = await CallAsync(this.client, "create_shelf", new() { ["name"] = category });
        foreach (var chunk in seriesIds.Distinct().Chunk(100))
        {
            await CallAsync(this.client, "edit_shelf_series", new() { ["shelfId"] = shelf.GetProperty("id").GetGuid(), ["addSeriesIds"] = chunk });
        }

        var sorted = await CallAsync(this.client, "search_books", new() { ["category"] = category, ["pageSize"] = 1 });
        var shelves = await CallAsync(this.client, "list_shelves", new() { ["seriesId"] = seriesIds[^1] });
        Assert.Multiple(() =>
        {
            Assert.That(sorted.GetProperty("totalCount").GetInt32(), Is.EqualTo(count));
            Assert.That(shelves.GetProperty("items")[0].GetProperty("totalSeries").GetInt32(), Is.EqualTo(count));
        });
    }

    /// <inheritdoc/>
    protected override async Task CreateLibraryAsync()
    {
        var profile = new UserModel { Username = "reader" };
        var otherProfile = new UserModel { Username = "other" };
        await using var database = await this.CreateDatabaseAsync();
        database.Profiles.AddRange(profile, otherProfile);
        await database.SaveChangesAsync();

        this.ProfileId = profile.Id;
        this.otherProfileId = otherProfile.Id;
    }

    private static Dictionary<string, object?> Edits(params object[] edits) => new() { ["edits"] = edits };

    private static Dictionary<string, object?> Delete(string type, params Guid[] ids) => new() { ["type"] = type, ["ids"] = ids };

    private static Dictionary<string, object?> Delete(string type, string? code, params Guid[] ids) => new() { ["type"] = type, ["ids"] = ids, ["confirmationCode"] = code };

    private static List<string?> Strings(JsonElement result, string property) =>
        result.GetProperty(property).EnumerateArray().Select(x => x.GetString()).ToList();

    private static string FullName(BookModel book)
    {
        var author = book.Authors.Single().Author;
        return $"{author.FirstName} {author.LastName}";
    }

    private static (Guid Id, string Name) GetItem(BookModel book, string type) => type switch
    {
        "Series" => (book.SeriesId, book.Series!.Name),
        "Author" => (book.Authors.Single().AuthorId, FullName(book)),
        "Category" => (book.Categories.Single().CategoryId, book.Categories.Single().Category.Name),
        _ => (book.Tags.Single().TagId, book.Tags.Single().Tag.Name),
    };

    private static async Task<string> CallWithErrorAsync(McpClient client, string tool, Dictionary<string, object?> arguments)
    {
        var result = await client.CallToolAsync(tool, arguments);
        var message = result.Content.OfType<TextContentBlock>().Single().Text;
        Assert.That(result.IsError, Is.True, message);
        return message;
    }

    private Task AllowDeletesAsync(bool allowed) => this.Factory.Services
        .GetRequiredService<IDynamicSettingsManager>()
        .SetAsync(StaticConstants.DynamicSettingMcpAllowDeletes, allowed);

    private Task<JsonElement> EditAsync(params object[] edits) => this.EditAsync(false, edits);

    private Task<JsonElement> EditAsync(bool preview, params object[] edits) =>
        CallAsync(this.client, "edit_books", new(Edits(edits)) { ["preview"] = preview });

    private async Task<BookModel> LoadBookAsync(Guid id)
    {
        await using var database = await this.CreateDatabaseAsync();
        return await database.Books
            .AsNoTracking()
            .Include(x => x.Series)
            .Include(x => x.Cover)
            .Include(x => x.Location!.FileInfo)
            .Include(x => x.Authors).ThenInclude(x => x.Author)
            .Include(x => x.Categories).ThenInclude(x => x.Category)
            .Include(x => x.Tags).ThenInclude(x => x.Tag)
            .AsSplitQuery()
            .SingleAsync(x => x.Id == id);
    }

    private async Task<BookModel> AddBookAsync(bool inLibrary = true)
    {
        var book = new BookModel
        {
            Title = "Title".Unique(),
            Description = "A description.",
            PageNumber = 300,
            IsPageNumberEstimated = true,
            ReleaseDate = new DateTime(1999, 12, 31, 23, 0, 0, DateTimeKind.Utc),
            Series = new SeriesModel { Name = "Series".Unique(), Rating = 8 },
            SeriesNumber = 3,
            Cover = new FileInfoModel { FilePath = "cover".Unique(), MimeType = "image/png", Sha256 = "a" },
            Location = new LocationModel { Type = LocationType.KapitelShelf, FileInfo = new FileInfoModel { FilePath = "file".Unique(), MimeType = "text/plain", Sha256 = "b" } },
            Authors = [new BookAuthorModel { Author = new AuthorModel { FirstName = "First", LastName = "Last".Unique() } }],
            Categories = [new BookCategoryModel { Category = new CategoryModel { Name = "Category".Unique() } }],
            Tags = [new BookTagModel { Tag = new TagModel { Name = "Tag".Unique() } }],
        };
        await using (var database = await this.CreateDatabaseAsync())
        {
            database.Books.Add(book);
            if (inLibrary)
            {
                database.LibrarySeries.Add(new LibrarySeriesModel { UserId = this.ProfileId, Series = book.Series });
            }

            await database.SaveChangesAsync();
        }

        // with the precision of the database
        return await this.LoadBookAsync(book.Id);
    }

    private async Task<List<Guid>> AddBooksAsync(int count, string author = "Bulk Author")
    {
        await using var database = await this.CreateDatabaseAsync();
        var names = author.Split(' ', 2);
        var authorModel = new AuthorModel { FirstName = names[0], LastName = names[1] };
        var books = Enumerable.Range(0, count)
            .Select(i => new BookModel
            {
                Title = $"Bulk {i}".Unique(),
                Description = "A hero levels up in a world with game mechanics.",
                Series = new SeriesModel { Name = $"Bulk series {i}".Unique(), Libraries = [new LibrarySeriesModel { UserId = this.ProfileId }] },
                Authors = [new BookAuthorModel { Author = authorModel }],
            })
            .ToList();
        database.Books.AddRange(books);
        await database.SaveChangesAsync();

        // autovacuum does this in the background, without it the database chooses very slow plans for new data
        await database.Database.ExecuteSqlRawAsync("ANALYZE");
        return books.Select(x => x.Id).ToList();
    }
}
