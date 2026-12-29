// <copyright file="McpServerTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.AccessToken;
using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.Extensions.Services;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mcp;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
using KapitelShelf.Data.Models;
using KapitelShelf.Data.Models.Shelves;
using KapitelShelf.Data.Models.User;
using KapitelShelf.Data.Models.Watchlists;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests;

/// <summary>
/// Exercises the access tokens and the MCP server against the real application and PostgreSQL.
/// </summary>
[TestFixture]
public class McpServerTests
{
    private const string SetupCode = "test-setup-code-for-the-deployment-12345";
    private const string Password = "a long test passphrase";

    private const string InitializeRequest = """
        {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}
        """;

    private static readonly string[] ToolNames =
        ["search_books", "get_book", "search_series", "list_series_books", "search_authors", "search_categories", "search_tags", "list_shelves", "list_shelf_series", "list_recently_read_books", "list_watchlist"];

    private static readonly string[] Volumes = ["The Hobbit", "The Silmarillion"];

    private static readonly string[] AccessibleShelves = ["Favorites", "Shared"];

    private static readonly string[] SharedShelves = ["Shared"];

    private static readonly string[] SharedSeries = ["Dune Saga", "Middle-earth"];

    private static readonly string[] SecondPage = ["The Silmarillion"];

    private PostgreSqlContainer postgres = null!;
    private DirectoryInfo dataDirectory = null!;
    private WebApplicationFactory<AccountsLogic> factory = null!;
    private HttpClient admin = null!;

    private Guid profileId;
    private BookModel hobbit = null!;
    private BookModel dune = null!;
    private Guid privateShelfId;

    /// <summary>
    /// Starts the application behind a path prefix, with an administrator, two profiles and a library.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeSetUp]
    public async Task GlobalSetup()
    {
        this.postgres = new PostgreSqlBuilder("postgres:16.8").WithDatabase("kapitelshelf").Build();
        await this.postgres.StartAsync();
        var options = new DbContextOptionsBuilder<KapitelShelfDBContext>()
            .UseNpgsql(this.postgres.GetConnectionString(), sql => sql.MigrationsAssembly("KapitelShelf.Data.Migrations"))
            .Options;
        await using (var database = new KapitelShelfDBContext(options))
        {
            await database.Database.MigrateAsync();
        }

        this.dataDirectory = Directory.CreateTempSubdirectory();
        this.factory = new WebApplicationFactory<AccountsLogic>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("KapitelShelf:SetupCode", SetupCode);
            builder.UseSetting("KapitelShelf:Domain", "https://books.example.com/api");
            builder.UseSetting("KapitelShelf:FrontendDomain", "https://books.example.com");
            builder.UseSetting("KapitelShelf:DataDir", this.dataDirectory.FullName);
            builder.UseSetting("KapitelShelf:Database:Host", $"{this.postgres.Hostname}:{this.postgres.GetMappedPublicPort(5432)}");
            builder.UseSetting("KapitelShelf:Database:Username", "postgres");
            builder.UseSetting("KapitelShelf:Database:Password", "postgres");
            builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
        });

        await this.factory.Services.GetRequiredService<IDynamicSettingsManager>().InitializeOnStartup();

        this.admin = this.CreateClient();
        await AssertStatusAsync(this.admin.PostAsJsonAsync("/setup", new SetupDTO { Username = "admin", Password = Password, Code = SetupCode }), HttpStatusCode.NoContent);
        await LoginAsync(this.admin, "admin");
        await this.CreateLibraryAsync();
    }

    /// <summary>
    /// Stops the application.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup()
    {
        this.admin?.Dispose();
        if (this.factory is not null)
        {
            await this.factory.DisposeAsync();
        }

        await this.postgres.DisposeAsync();
        this.dataDirectory?.Delete(recursive: true);
    }

    /// <summary>
    /// Turns the MCP server on before each test.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public Task SetUp() => this.SetEnabledAsync(true);

    /// <summary>
    /// Verifies that the MCP server is off until it is turned on.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Server_IsOffByDefault()
    {
        await using (var database = await this.CreateDatabaseAsync())
        {
            await database.Settings.Where(x => x.Key == StaticConstants.DynamicSettingMcpEnabled).ExecuteDeleteAsync();
        }

        var settings = this.factory.Services.GetRequiredService<IDynamicSettingsManager>();
        await settings.InitializeOnStartup();

        Assert.That((await settings.GetAsync<bool>(StaticConstants.DynamicSettingMcpEnabled)).Value, Is.False);
    }

    /// <summary>
    /// Verifies that turning the server off also applies to clients that are already connected.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Server_RejectsClients_WhenTurnedOff()
    {
        var token = await this.CreateTokenAsync();
        await using var client = await this.ConnectAsync(token);
        Assert.That((await client.ListToolsAsync()).Select(x => x.Name), Is.EquivalentTo(ToolNames));

        await this.SetEnabledAsync(false);

        Assert.That(async () => await client.CallToolAsync("search_books"), Throws.InstanceOf<HttpRequestException>());
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.Forbidden);
    }

    /// <summary>
    /// Verifies that the server only accepts valid access tokens, not even the login cookie.
    /// </summary>
    /// <param name="authorization">The authorization header.</param>
    /// <param name="challenge">The expected challenge.</param>
    /// <returns>A task.</returns>
    [TestCase(null, "Bearer")]
    [TestCase("Bearer", "Bearer")]
    [TestCase("Bearer unknown", "Bearer error=\"invalid_token\"")]
    [TestCase("Basic YWRtaW46YWRtaW4=", "Bearer")]
    public async Task Server_RejectsInvalidTokens(string? authorization, string challenge)
    {
        using var request = CreateInitializeRequest();
        if (authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        // this client is logged in
        var response = await AssertStatusAsync(this.admin.SendAsync(request), HttpStatusCode.Unauthorized);
        Assert.That(response.Headers.WwwAuthenticate.ToString(), Is.EqualTo(challenge));
    }

    /// <summary>
    /// Verifies what assistants learn about the server and its tools before they use them.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Server_DescribesItselfAndItsTools()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await client.ListToolsAsync(new ListToolsRequestParams());

        Assert.Multiple(() =>
        {
            Assert.That(client.ServerInfo!.Name, Is.EqualTo("kapitelshelf"));
            Assert.That(client.ServerInfo!.Version, Does.Match(@"^\d+\.\d+\.\d+$"));
            Assert.That(client.ServerInstructions, Does.Contain("library"));
            Assert.That(result.Tools.Select(x => x.Name), Is.Ordered);
            Assert.That(result.TimeToLive, Is.GreaterThan(TimeSpan.Zero));
            foreach (var tool in result.Tools)
            {
                Assert.That(tool.Annotations?.ReadOnlyHint, Is.True, tool.Name);
                Assert.That(tool.OutputSchema, Is.Not.Null, tool.Name);

                // some clients only support a single type
                Assert.That(tool.InputSchema.GetRawText() + tool.OutputSchema?.GetRawText(), Does.Not.Contain("null").And.Not.Contain("\"type\":["), tool.Name);
                Assert.That(tool.InputSchema.GetProperty("properties").EnumerateObject().All(x => x.Value.TryGetProperty("description", out _)), Is.True, tool.Name);
            }

            var pageSize = result.Tools.Single(x => x.Name == "search_books").InputSchema.GetProperty("properties").GetProperty("pageSize");
            Assert.That(pageSize.GetProperty("maximum").GetInt32(), Is.EqualTo(LibraryTools.MaxPageSize));
        });
    }

    /// <summary>
    /// Verifies that a token cannot flood the server, and does not affect other tokens.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Server_LimitsRequests()
    {
        var token = await this.CreateTokenAsync();

        // the time window can restart in between
        var responses = new List<HttpResponseMessage>();
        for (var i = 0; i <= McpExtensions.RequestsPerMinute * 2 && responses.LastOrDefault()?.StatusCode != HttpStatusCode.TooManyRequests; i++)
        {
            responses.Add(await this.InitializeAsync(token));
        }

        Assert.Multiple(() =>
        {
            Assert.That(responses, Has.Count.GreaterThan(McpExtensions.RequestsPerMinute));
            Assert.That(responses[^1].StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(responses[^1].Headers.RetryAfter, Is.Not.Null);
        });
        await AssertStatusAsync(this.InitializeAsync(await this.CreateTokenAsync()), HttpStatusCode.OK);
    }

    /// <summary>
    /// Verifies that the csrf protection does not block clients, because they do not use the login cookie.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Server_AcceptsOtherOrigins()
    {
        using var client = this.CreateClient();
        using var request = CreateInitializeRequest();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await this.CreateTokenAsync());
        request.Headers.Add("Origin", "https://assistant.example.com");

        await AssertStatusAsync(client.SendAsync(request), HttpStatusCode.OK);
    }

    /// <summary>
    /// Verifies that access tokens do not work for the rest of the api.
    /// </summary>
    /// <param name="url">The url.</param>
    /// <returns>A task.</returns>
    [TestCase("/books")]
    [TestCase("/auth/me")]
    [TestCase("/access-tokens")]
    public async Task Token_OnlyWorksForMcp(string url)
    {
        using var client = this.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await this.CreateTokenAsync());

        await AssertStatusAsync(client.GetAsync(url), HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Verifies that a token is only shown once, and stored as a hash.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Token_IsOnlyShownOnce_AndCanBeRevoked()
    {
        var name = "token".Unique();
        var token = await this.CreateTokenAsync(name);
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.OK);

        var json = await this.admin.GetStringAsync($"/access-tokens?userId={this.profileId}");
        var listed = (await this.admin.GetFromJsonAsync<List<AccessTokenDTO>>($"/access-tokens?userId={this.profileId}"))!.Single(x => x.Name == name);
        await using var database = await this.CreateDatabaseAsync();
        var stored = await database.AccessTokens.SingleAsync(x => x.Id == listed.Id);
        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Not.Contain(token).And.Not.Contain("hash").IgnoreCase);
            Assert.That(listed.Scope, Is.EqualTo(AccessTokenScopeDTO.ReadWrite));
            Assert.That(stored.UserId, Is.EqualTo(this.profileId));
            Assert.That(stored.TokenHash, Has.Length.EqualTo(32));
            Assert.That(stored.TokenHash, Is.Not.EqualTo(Encoding.UTF8.GetBytes(token)));
        });

        // other profiles do not see it
        Assert.That(await this.admin.GetFromJsonAsync<List<AccessTokenDTO>>($"/access-tokens?userId={Guid.NewGuid()}"), Is.Empty);

        await AssertStatusAsync(this.admin.DeleteAsync($"/access-tokens/{listed.Id}"), HttpStatusCode.NoContent);
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(this.admin.DeleteAsync($"/access-tokens/{listed.Id}"), HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies that invalid tokens cannot be created.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Token_IsNotCreated_WhenInputIsInvalid()
    {
        await AssertStatusAsync(this.admin.PostAsJsonAsync("/access-tokens", new { name = "test", scope = 0, userId = Guid.NewGuid() }), HttpStatusCode.NotFound);
        await AssertStatusAsync(this.admin.PostAsJsonAsync("/access-tokens", new { name = " ", scope = 0, userId = this.profileId }), HttpStatusCode.BadRequest);
        await AssertStatusAsync(this.admin.PostAsJsonAsync("/access-tokens", new { name = "test", scope = 7, userId = this.profileId }), HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies that users only manage their own tokens, which stop working while they cannot log in.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Token_BelongsToAccount_AndNeedsActiveAccount()
    {
        var username = "reader".Unique();
        await AssertStatusAsync(
            this.admin.PostAsJsonAsync("/accounts", new CreateAccountDTO { Username = username, Password = Password, Role = AccountRoles.User }),
            HttpStatusCode.NoContent);
        var accountId = (await this.admin.GetFromJsonAsync<List<AccountDTO>>("/accounts"))!.Single(x => x.Username == username).Id;
        using var reader = this.CreateClient();
        await LoginAsync(reader, username);

        var token = await this.CreateTokenAsync(client: reader);
        var tokenId = (await reader.GetFromJsonAsync<List<AccessTokenDTO>>($"/access-tokens?userId={this.profileId}"))!.Single().Id;
        Assert.That((await this.admin.GetFromJsonAsync<List<AccessTokenDTO>>($"/access-tokens?userId={this.profileId}"))!.Select(x => x.Id), Does.Not.Contain(tokenId));
        await AssertStatusAsync(this.admin.DeleteAsync($"/access-tokens/{tokenId}"), HttpStatusCode.NotFound);
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.OK);

        // disabled
        await this.admin.PutAsJsonAsync($"/accounts/{accountId}/disabled", new SetAccountDisabledDTO { Disabled = true });
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.Unauthorized);
        await this.admin.PutAsJsonAsync($"/accounts/{accountId}/disabled", new SetAccountDisabledDTO { Disabled = false });
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.OK);

        // no access
        await this.admin.PutAsJsonAsync($"/accounts/{accountId}/role", new SetAccountRoleDTO { Role = null });
        await AssertStatusAsync(this.InitializeAsync(token), HttpStatusCode.Unauthorized);

        // deleted
        await AssertStatusAsync(this.admin.DeleteAsync($"/accounts/{accountId}"), HttpStatusCode.NoContent);
        await using var database = await this.CreateDatabaseAsync();
        Assert.That(await database.AccessTokens.AnyAsync(x => x.Id == tokenId), Is.False);
    }

    /// <summary>
    /// Verifies that the lists contain the library of the profile, or all books on request.
    /// </summary>
    /// <param name="tool">The tool.</param>
    /// <param name="own">The names in the library.</param>
    /// <param name="all">All names.</param>
    /// <returns>A task.</returns>
    [TestCase("search_books", new[] { "The Hobbit", "The Silmarillion" }, new[] { "Dune", "The Hobbit", "The Silmarillion" })]
    [TestCase("search_series", new[] { "Middle-earth" }, new[] { "Dune Saga", "Middle-earth" })]
    [TestCase("search_authors", new[] { "J. R. R. Tolkien" }, new[] { "Frank Herbert", "J. R. R. Tolkien" })]
    [TestCase("search_categories", new[] { "Fantasy" }, new[] { "Fantasy", "Science Fiction" })]
    [TestCase("search_tags", new[] { "dragons" }, new[] { "desert", "dragons" })]
    public async Task Lists_ContainLibrary_OrAllBooks(string tool, string[] own, string[] all)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var library = await CallAsync(client, tool);
        var allBooks = await CallAsync(client, tool, new() { ["includeAllBooks"] = true });

        Assert.Multiple(() =>
        {
            Assert.That(GetNames(library), Is.EqualTo(own));
            Assert.That(GetNames(allBooks), Is.EqualTo(all));
        });
    }

    /// <summary>
    /// Verifies the search of every list.
    /// </summary>
    /// <param name="tool">The tool.</param>
    /// <param name="query">The search term.</param>
    /// <param name="expected">The best match.</param>
    /// <returns>A task.</returns>
    [TestCase("search_books", "dune", "Dune")]
    [TestCase("search_books", "Herbert", "Dune")]
    [TestCase("search_series", "saga", "Dune Saga")]
    [TestCase("search_authors", "frank", "Frank Herbert")]
    [TestCase("search_categories", "science", "Science Fiction")]
    [TestCase("search_tags", "desert", "desert")]
    public async Task Search_FindsMatches(string tool, string query, string expected)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, tool, new() { ["query"] = query, ["includeAllBooks"] = true });

        Assert.That(GetNames(result), Is.EqualTo(new[] { expected }));
    }

    /// <summary>
    /// Verifies that the metadata filters only match full names.
    /// </summary>
    /// <param name="argument">The argument.</param>
    /// <param name="value">The name.</param>
    /// <param name="expected">The titles of the books.</param>
    /// <returns>A task.</returns>
    [TestCase("author", "j. r. r. tolkien", new[] { "The Hobbit", "The Silmarillion" })]
    [TestCase("author", "Tolkien", new string[0])]
    [TestCase("category", "Fantasy", new[] { "The Hobbit" })]
    [TestCase("category", "Fantas_", new string[0])]
    [TestCase("category", "%", new string[0])]
    [TestCase("tag", "desert", new[] { "Dune" })]
    public async Task SearchBooks_FiltersByNames(string argument, string value, string[] expected)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { [argument] = value, ["includeAllBooks"] = true });

        Assert.Multiple(() =>
        {
            Assert.That(GetNames(result), Is.EqualTo(expected));
            Assert.That(result.TryGetProperty("hint", out _), Is.EqualTo(expected.Length == 0));
        });
    }

    /// <summary>
    /// Verifies the sorting. Books without a value are always last.
    /// </summary>
    /// <param name="sortBy">The field.</param>
    /// <param name="descending">Whether to sort in descending order.</param>
    /// <param name="expected">The first title.</param>
    /// <returns>A task.</returns>
    [TestCase("Pages", true, "The Hobbit")]
    [TestCase("Release", true, "Dune")]
    [TestCase("Rating", true, "The Hobbit")]
    [TestCase("Default", true, "The Silmarillion")]
    [TestCase("Author", false, "Dune")]
    public async Task SearchBooks_Sorts(string sortBy, bool descending, string expected)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["sortBy"] = sortBy, ["descending"] = descending, ["includeAllBooks"] = true });

        Assert.That(GetNames(result)[0], Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies that an empty result in the library explains how to find other books.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Search_ExplainsLibrary_WhenNothingIsFound()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["query"] = "arrakis" });

        Assert.That(result.GetProperty("hint").GetString(), Does.Contain("spelling").And.Contain("includeAllBooks"));
    }

    /// <summary>
    /// Verifies that release dates do not shift by a day because of the time zone.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SearchBooks_ReturnsLocalReleaseDate()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["query"] = "dune", ["includeAllBooks"] = true });

        Assert.That(result.GetProperty("items")[0].GetProperty("releaseDate").GetString(), Is.EqualTo("1965-08-01"));
    }

    /// <summary>
    /// Verifies that only the reading history of the profile is returned.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ListRecentlyReadBooks_ReturnsOwnBooks()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "list_recently_read_books");

        var book = result.GetProperty("items").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(book.GetProperty("title").GetString(), Is.EqualTo("The Hobbit"));
            Assert.That(book.GetProperty("seriesName").GetString(), Is.EqualTo("Middle-earth"));
            Assert.That(book.GetProperty("ownRating").GetInt32(), Is.EqualTo(9));
        });
    }

    /// <summary>
    /// Verifies that only the watchlist of the profile is returned, with the new volumes.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ListWatchlist_ReturnsNewVolumes()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "list_watchlist");

        var series = result.GetProperty("items").EnumerateArray().Single();
        var volume = series.GetProperty("newVolumes").EnumerateArray().Single();
        Assert.Multiple(() =>
        {
            Assert.That(series.GetProperty("seriesName").GetString(), Is.EqualTo("Middle-earth"));
            Assert.That(volume.GetProperty("title").GetString(), Is.EqualTo("Die Gefährten"));
            Assert.That(volume.GetProperty("releaseDate").GetString(), Is.EqualTo("2030-01-31"));
        });
    }

    /// <summary>
    /// Verifies the filter for missing metadata.
    /// </summary>
    /// <param name="missing">The missing metadata.</param>
    /// <param name="expected">The titles of the books.</param>
    /// <returns>A task.</returns>
    [TestCase(new[] { "Category" }, new[] { "The Silmarillion" })]
    [TestCase(new[] { "Tag" }, new[] { "The Silmarillion" })]
    [TestCase(new[] { "Author" }, new string[0])]
    [TestCase(new[] { "Description" }, new[] { "The Silmarillion" })]
    [TestCase(new[] { "ReleaseDate" }, new[] { "The Hobbit", "The Silmarillion" })]
    [TestCase(new[] { "PageNumber" }, new[] { "Dune", "The Silmarillion" })]
    [TestCase(new[] { "Cover" }, new[] { "Dune", "The Hobbit", "The Silmarillion" })]
    [TestCase(new[] { "Category", "PageNumber" }, new[] { "Dune", "The Silmarillion" })]
    public async Task SearchBooks_FindsMissingMetadata(string[] missing, string[] expected)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["missingMetadata"] = missing, ["includeAllBooks"] = true });

        Assert.That(GetNames(result), Is.EqualTo(expected));
    }

    /// <summary>
    /// Verifies the pagination.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Lists_ArePaginated()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["includeAllBooks"] = true, ["page"] = 2, ["pageSize"] = 2 });

        Assert.Multiple(() =>
        {
            Assert.That(GetNames(result), Is.EqualTo(SecondPage));
            Assert.That(result.GetProperty("page").GetInt32(), Is.EqualTo(2));
            Assert.That(result.GetProperty("totalPages").GetInt32(), Is.EqualTo(2));
            Assert.That(result.GetProperty("totalCount").GetInt32(), Is.EqualTo(3));
        });
    }

    /// <summary>
    /// Verifies that the details contain the metadata, but no notes of other profiles.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task GetBook_ReturnsDetails_WithoutNotesOfOthers()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "get_book", new() { ["bookId"] = this.hobbit.Id });

        var book = result.GetProperty("book");
        Assert.Multiple(() =>
        {
            Assert.That(book.GetProperty("title").GetString(), Is.EqualTo("The Hobbit"));
            Assert.That(book.GetProperty("seriesName").GetString(), Is.EqualTo("Middle-earth"));
            Assert.That(book.GetProperty("categories")[0].GetString(), Is.EqualTo("Fantasy"));
            Assert.That(result.GetProperty("description").GetString(), Is.EqualTo("There and back again."));
            Assert.That(book.GetProperty("averageRating").GetInt32(), Is.EqualTo(7));
            Assert.That(book.GetProperty("ownRating").GetInt32(), Is.EqualTo(9));
            Assert.That(result.GetProperty("ownNotes").GetString(), Is.EqualTo("My notes"));
            Assert.That(result.GetProperty("inLibrary").GetBoolean(), Is.True);
            Assert.That(result.GetProperty("url").GetString(), Is.EqualTo($"https://books.example.com/library/books/{this.hobbit.Id}"));
            Assert.That(book.TryGetProperty("releaseDate", out _), Is.False);
            Assert.That(result.GetRawText(), Does.Not.Contain("Private notes"));
        });

        // reading the details is no visit of the profile
        await using var database = await this.CreateDatabaseAsync();
        Assert.That(await database.VisitedBooks.AnyAsync(), Is.False);
    }

    /// <summary>
    /// Verifies that the books of a series are ordered by volume.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ListSeriesBooks_ReturnsVolumes()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "list_series_books", new() { ["seriesId"] = this.hobbit.SeriesId });

        Assert.Multiple(() =>
        {
            Assert.That(GetNames(result), Is.EqualTo(Volumes));
            Assert.That(result.GetProperty("items")[0].GetProperty("seriesName").GetString(), Is.EqualTo("Middle-earth"));
        });
    }

    /// <summary>
    /// Verifies that only own and shared shelves are accessible, with their series in order.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Shelves_AreOwnOrShared()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var shelves = await CallAsync(client, "list_shelves");
        var secondPage = await CallAsync(client, "list_shelves", new() { ["page"] = 2, ["pageSize"] = 1 });
        var withDune = await CallAsync(client, "list_shelves", new() { ["seriesId"] = this.dune.SeriesId });
        var shared = withDune.GetProperty("items")[0];
        var series = await CallAsync(client, "list_shelf_series", new() { ["shelfId"] = shared.GetProperty("id").GetGuid() });
        var other = await client.CallToolAsync("list_shelf_series", new Dictionary<string, object?> { ["shelfId"] = this.privateShelfId });

        Assert.Multiple(() =>
        {
            Assert.That(GetNames(shelves), Is.EquivalentTo(AccessibleShelves));
            Assert.That(secondPage.GetProperty("items").GetArrayLength(), Is.EqualTo(1));
            Assert.That(secondPage.GetProperty("totalCount").GetInt32(), Is.EqualTo(2));
            Assert.That(GetNames(withDune), Is.EqualTo(SharedShelves));
            Assert.That(shared.GetProperty("owner").GetString(), Is.EqualTo("other"));
            Assert.That(shared.GetProperty("totalSeries").GetInt32(), Is.EqualTo(2));
            Assert.That(GetNames(series), Is.EqualTo(SharedSeries));
            Assert.That(other.IsError, Is.True);
            Assert.That(other.Content.OfType<TextContentBlock>().Single().Text, Does.Contain("There is no shelf with the id"));
        });
    }

    /// <summary>
    /// Verifies that errors explain the problem, but contain no internal details.
    /// </summary>
    /// <param name="tool">The tool.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="value">The invalid value.</param>
    /// <param name="expected">The expected message.</param>
    /// <returns>A task.</returns>
    [TestCase("search_books", "page", 0, "'page' must be between 1 and")]
    [TestCase("search_books", "page", int.MaxValue, "'page' must be between 1 and")]
    [TestCase("search_tags", "pageSize", 51, "'pageSize' must be between 1 and 50")]
    [TestCase("search_books", "page", "abc", "The arguments are not valid")]
    [TestCase("search_books", "missingMetadata", "Series", "The arguments are not valid")]
    [TestCase("get_book", "bookId", "abc", "'bookId' must be a valid id")]
    [TestCase("get_book", "bookId", "6c3f7c0e-6d3f-4d27-93f3-111111111111", "There is no book with the id")]
    [TestCase("get_book", "id", "abc", "Unknown arguments: id. 'get_book' accepts: bookId.")]
    [TestCase("search_books", "title", "Dune", "Unknown arguments: title. 'search_books' accepts: query,")]
    [TestCase("search_books", "sortBy", "Price", "The arguments are not valid")]
    [TestCase("list_shelves", "seriesId", "6c3f7c0e-6d3f-4d27-93f3-111111111111", "There is no series with the id")]
    [TestCase("list_shelf_series", "shelfId", "abc", "'shelfId' must be a valid id")]
    [TestCase("list_series_books", "seriesId", "6c3f7c0e-6d3f-4d27-93f3-111111111111", "There is no series with the id")]
    public async Task InvalidInput_ReturnsClearError(string tool, string argument, object value, string expected)
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await client.CallToolAsync(tool, new Dictionary<string, object?> { [argument] = value });

        var message = result.Content.OfType<TextContentBlock>().Single().Text;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(message, Does.Contain(expected));
            Assert.That(message, Does.Not.Contain("Exception").And.Not.Contain("System.").And.Not.Contain("KapitelShelf."));
        });
    }

    /// <summary>
    /// Verifies that clients can still send null for optional arguments.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task OptionalArguments_CanBeNull()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var result = await CallAsync(client, "search_books", new() { ["query"] = null, ["author"] = null, ["missingMetadata"] = null });

        Assert.That(GetNames(result), Is.EqualTo(Volumes));
    }

    /// <summary>
    /// Verifies that long search terms and missing arguments are explained.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task InvalidInput_ExplainsLimits()
    {
        await using var client = await this.ConnectAsync(await this.CreateTokenAsync());

        var missing = await client.CallToolAsync("get_book");
        var tooLong = await client.CallToolAsync("search_books", new Dictionary<string, object?> { ["query"] = new string('a', LibraryTools.MaxQueryLength + 1) });

        Assert.Multiple(() =>
        {
            Assert.That(missing.Content.OfType<TextContentBlock>().Single().Text, Does.Contain("Missing arguments: bookId."));
            Assert.That(tooLong.Content.OfType<TextContentBlock>().Single().Text, Does.Contain("'query' must not be longer than 200"));
        });
    }

    private static HttpRequestMessage CreateInitializeRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(InitializeRequest, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return request;
    }

    private static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?>? arguments = null)
    {
        var result = await client.CallToolAsync(tool, arguments);
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        Assert.That(result.IsError, Is.Not.True, text);

        // clients can use either of them
        Assert.Multiple(() =>
        {
            Assert.That(JsonElement.DeepEquals(JsonElement.Parse(text), result.StructuredContent!.Value), Is.True);
            Assert.That(text, Does.Not.Contain("\\u").And.Not.Contain(":null"));
        });
        return result.StructuredContent!.Value;
    }

    private static List<string?> GetNames(JsonElement page) => page.GetProperty("items").EnumerateArray()
        .Select(x => (x.TryGetProperty("title", out var title) ? title : x.GetProperty("name")).GetString())
        .ToList();

    private static async Task LoginAsync(HttpClient client, string username)
    {
        var response = await AssertStatusAsync(client.PostAsJsonAsync("/auth/login", new LoginDTO { Username = username, Password = Password }), HttpStatusCode.NoContent);

        // the cookie belongs to the public path, which the reverse proxy strips
        client.DefaultRequestHeaders.Add("Cookie", response.Headers.GetValues("Set-Cookie").Single().Split(';')[0]);
    }

    private static async Task<HttpResponseMessage> AssertStatusAsync(Task<HttpResponseMessage> request, HttpStatusCode status)
    {
        var response = await request;
        Assert.That(response.StatusCode, Is.EqualTo(status), await response.Content.ReadAsStringAsync());
        return response;
    }

    private HttpClient CreateClient() => this.factory.CreateDefaultClient(new Uri("https://books.example.com"));

    private async Task<HttpResponseMessage> InitializeAsync(string token)
    {
        using var client = this.CreateClient();
        using var request = CreateInitializeRequest();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private Task<McpClient> ConnectAsync(string token) => McpClient.CreateAsync(new HttpClientTransport(
        new HttpClientTransportOptions
        {
            Endpoint = new Uri("https://books.example.com/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
        },
        this.CreateClient(),
        ownsHttpClient: true));

    private async Task<string> CreateTokenAsync(string name = "test", HttpClient? client = null)
    {
        var request = new CreateAccessTokenDTO { Name = name, Scope = AccessTokenScopeDTO.ReadWrite, UserId = this.profileId };
        var response = await AssertStatusAsync((client ?? this.admin).PostAsJsonAsync("/access-tokens", request), HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CreatedAccessTokenDTO>())!.Token;
    }

    private Task SetEnabledAsync(bool enabled) => this.factory.Services
        .GetRequiredService<IDynamicSettingsManager>()
        .SetAsync(StaticConstants.DynamicSettingMcpEnabled, enabled);

    private Task<KapitelShelfDBContext> CreateDatabaseAsync() => this.factory.Services
        .GetRequiredService<IDbContextFactory<KapitelShelfDBContext>>()
        .CreateDbContextAsync();

    private async Task CreateLibraryAsync()
    {
        var profile = new UserModel { Username = "reader" };
        var otherProfile = new UserModel { Username = "other" };
        var middleEarth = new SeriesModel { Name = "Middle-earth" };
        var tolkien = new AuthorModel { FirstName = "J.", LastName = "R. R. Tolkien" };

        this.hobbit = new BookModel
        {
            Title = "The Hobbit",
            Description = "There and back again.",
            PageNumber = 310,
            Series = middleEarth,
            SeriesNumber = 1,
            Authors = [new BookAuthorModel { Author = tolkien }],
            Categories = [new BookCategoryModel { Category = new CategoryModel { Name = "Fantasy" } }],
            Tags = [new BookTagModel { Tag = new TagModel { Name = "dragons" } }],
            UserMetadata =
            [
                new UserBookMetadataModel { User = profile, Rating = 9, Notes = "My notes" },
                new UserBookMetadataModel { User = otherProfile, Rating = 5, Notes = "Private notes" },
            ],
        };
        var silmarillion = new BookModel
        {
            Title = "The Silmarillion",
            Description = string.Empty,
            Series = middleEarth,
            SeriesNumber = 2,
            Authors = [new BookAuthorModel { Author = tolkien }],
        };
        this.dune = new BookModel
        {
            Title = "Dune",
            Description = "Spice on Arrakis.",
            ReleaseDate = new DateTime(1965, 7, 31, 22, 0, 0, DateTimeKind.Utc), // midnight in Germany
            Series = new SeriesModel { Name = "Dune Saga" },
            SeriesNumber = 1,
            Authors = [new BookAuthorModel { Author = new AuthorModel { FirstName = "Frank", LastName = "Herbert" } }],
            Categories = [new BookCategoryModel { Category = new CategoryModel { Name = "Science Fiction" } }],
            Tags = [new BookTagModel { Tag = new TagModel { Name = "desert" } }],
        };

        await using var database = await this.CreateDatabaseAsync();
        database.Profiles.AddRange(profile, otherProfile);
        database.Books.AddRange(this.hobbit, silmarillion, this.dune);
        database.LibrarySeries.Add(new LibrarySeriesModel { User = profile, Series = middleEarth });
        database.LibrarySeries.Add(new LibrarySeriesModel { User = otherProfile, Series = this.dune.Series! });
        var privateShelf = new ShelfModel { Name = "Private", Owner = otherProfile, Series = [new ShelfSeriesModel { Series = middleEarth }] };
        database.Shelves.AddRange(
            new ShelfModel { Name = "Favorites", Owner = profile, Series = [new ShelfSeriesModel { Series = middleEarth }] },
            new ShelfModel
            {
                Name = "Shared",
                Owner = otherProfile,
                Members = [new ShelfMemberModel { User = profile }],
                Series =
                [
                    new ShelfSeriesModel { Series = middleEarth, Position = 1 },
                    new ShelfSeriesModel { Series = this.dune.Series!, Position = 0 },
                ],
            },
            privateShelf);
        database.ReadingBooks.AddRange(
            new ReadingBooksModel { Book = this.hobbit, User = profile, LastReadAt = DateTime.UtcNow },
            new ReadingBooksModel { Book = this.dune, User = otherProfile, LastReadAt = DateTime.UtcNow });
        database.Watchlist.AddRange(
            new WatchlistModel { Series = middleEarth, User = profile },
            new WatchlistModel { Series = this.dune.Series!, User = otherProfile });
        database.WatchlistResults.Add(new WatchlistResultModel { Series = middleEarth, Title = "Die Gefährten", Volume = 3, LocationUrl = "https://example.com/book", ReleaseDate = "2030-01-31", Authors = ["J. R. R. Tolkien"] });
        await database.SaveChangesAsync();

        this.profileId = profile.Id;
        this.privateShelfId = privateShelf.Id;
    }
}
