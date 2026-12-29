// <copyright file="McpTestBase.cs" company="KapitelShelf">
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
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using KapitelShelf.Data;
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
/// Runs the real application with the MCP server and PostgreSQL.
/// </summary>
public abstract class McpTestBase
{
    private protected const string Password = "a long test passphrase";

    private const string SetupCode = "test-setup-code-for-the-deployment-12345";

    private const string InitializeRequest = """
        {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}
        """;

    private PostgreSqlContainer postgres = null!;
    private DirectoryInfo dataDirectory = null!;

    /// <summary>
    /// Gets the application.
    /// </summary>
    protected WebApplicationFactory<AccountsLogic> Factory { get; private set; } = null!;

    /// <summary>
    /// Gets the client of the administrator.
    /// </summary>
    protected HttpClient Admin { get; private set; } = null!;

    /// <summary>
    /// Gets or sets the profile of the access tokens.
    /// </summary>
    protected Guid ProfileId { get; set; }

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
        this.Factory = new WebApplicationFactory<AccountsLogic>().WithWebHostBuilder(builder =>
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

        await this.Factory.Services.GetRequiredService<IDynamicSettingsManager>().InitializeOnStartup();

        this.Admin = this.CreateClient();
        await AssertStatusAsync(this.Admin.PostAsJsonAsync("/setup", new SetupDTO { Username = "admin", Password = Password, Code = SetupCode }), HttpStatusCode.NoContent);
        await LoginAsync(this.Admin, "admin");
        await this.CreateLibraryAsync();
    }

    /// <summary>
    /// Stops the application.
    /// </summary>
    /// <returns>A task.</returns>
    [OneTimeTearDown]
    public async Task Cleanup()
    {
        this.Admin?.Dispose();
        if (this.Factory is not null)
        {
            await this.Factory.DisposeAsync();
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
    /// Creates the profiles and books, and sets the profile.
    /// </summary>
    /// <returns>A task.</returns>
    protected abstract Task CreateLibraryAsync();

    private protected static HttpRequestMessage CreateInitializeRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(InitializeRequest, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return request;
    }

    private protected static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?>? arguments = null)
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

    private protected static List<string?> GetNames(JsonElement page) => page.GetProperty("items").EnumerateArray()
        .Select(x => (x.TryGetProperty("title", out var title) ? title : x.GetProperty("name")).GetString())
        .ToList();

    private protected static async Task LoginAsync(HttpClient client, string username)
    {
        var response = await AssertStatusAsync(client.PostAsJsonAsync("/auth/login", new LoginDTO { Username = username, Password = Password }), HttpStatusCode.NoContent);

        // the cookie belongs to the public path, which the reverse proxy strips
        client.DefaultRequestHeaders.Add("Cookie", response.Headers.GetValues("Set-Cookie").Single().Split(';')[0]);
    }

    private protected static async Task<HttpResponseMessage> AssertStatusAsync(Task<HttpResponseMessage> request, HttpStatusCode status)
    {
        var response = await request;
        Assert.That(response.StatusCode, Is.EqualTo(status), await response.Content.ReadAsStringAsync());
        return response;
    }

    private protected HttpClient CreateClient() => this.Factory.CreateDefaultClient(new Uri("https://books.example.com"));

    private protected async Task<HttpResponseMessage> InitializeAsync(string token)
    {
        using var client = this.CreateClient();
        using var request = CreateInitializeRequest();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private protected Task<McpClient> ConnectAsync(string token, McpClientOptions? options = null) => McpClient.CreateAsync(
        new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri("https://books.example.com/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" },
            },
            this.CreateClient(),
            ownsHttpClient: true),
        options);

    private protected async Task<string> CreateTokenAsync(string name = "test", HttpClient? client = null, AccessTokenScopeDTO scope = AccessTokenScopeDTO.ReadWrite)
    {
        var request = new CreateAccessTokenDTO { Name = name, Scope = scope, UserId = this.ProfileId };
        var response = await AssertStatusAsync((client ?? this.Admin).PostAsJsonAsync("/access-tokens", request), HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CreatedAccessTokenDTO>())!.Token;
    }

    private protected Task SetEnabledAsync(bool enabled) => this.Factory.Services
        .GetRequiredService<IDynamicSettingsManager>()
        .SetAsync(StaticConstants.DynamicSettingMcpEnabled, enabled);

    private protected Task<KapitelShelfDBContext> CreateDatabaseAsync() => this.Factory.Services
        .GetRequiredService<IDbContextFactory<KapitelShelfDBContext>>()
        .CreateDbContextAsync();
}
