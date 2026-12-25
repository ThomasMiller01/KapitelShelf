// <copyright file="AuthenticationTests.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using KapitelShelf.Api.DTOs;
using KapitelShelf.Api.DTOs.Account;
using KapitelShelf.Api.DTOs.Notifications;
using KapitelShelf.Api.Logic;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Data;
using KapitelShelf.Data.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Testcontainers.PostgreSql;

namespace KapitelShelf.Api.Tests;

/// <summary>
/// Exercises local and external login against the real application and PostgreSQL.
/// </summary>
[TestFixture]
public class AuthenticationTests
{
    private const string SetupCode = "test-setup-code-for-the-deployment-12345";
    private const string Password = "a long test passphrase";
    private const string NewPassword = "another long test passphrase";

    private const string AppOrigin = "https://localhost";
    private const string AppVerifier = "the-secret-of-the-app";

    private static readonly string[] ProviderNames = ["family", "friends"];

    private static readonly string[] PublicEndpoints =
    [
        "GET /setup",
        "POST /setup",
        "POST /auth/login",
        "GET /auth/providers",
        "GET /auth/providers/{name}/login",
        "GET /auth/external-callback",
        "POST /auth/app-login",
        "POST /auth/logout",
        "GET /health/live",
        "GET /health/ready",
        "GET /health/startup",
    ];

    private PostgreSqlContainer postgres = null!;
    private DirectoryInfo dataDirectory = null!;
    private WebApplicationFactory<AccountsLogic> factory = null!;
    private HttpClient client = null!;

    /// <summary>
    /// Starts the application with two providers behind a path prefix.
    /// </summary>
    /// <returns>A task.</returns>
    [SetUp]
    public async Task SetUp()
    {
        this.postgres = new PostgreSqlBuilder().WithImage("postgres:16.8").WithDatabase("kapitelshelf").Build();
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
            builder.UseSetting("KapitelShelf:DataDir", this.dataDirectory.FullName);
            builder.UseSetting("KapitelShelf:Database:Host", $"{this.postgres.Hostname}:{this.postgres.GetMappedPublicPort(5432)}");
            builder.UseSetting("KapitelShelf:Database:Username", "postgres");
            builder.UseSetting("KapitelShelf:Database:Password", "postgres");
            foreach (var (index, name) in ProviderNames.Index())
            {
                var prefix = $"KapitelShelf:OpenIdConnectProviders:{index}";
                builder.UseSetting($"{prefix}:Name", name);
                builder.UseSetting($"{prefix}:DisplayName", $"Login {name}");
                builder.UseSetting($"{prefix}:Authority", $"https://{name}.example.com");
                builder.UseSetting($"{prefix}:ClientId", "kapitelshelf");
                builder.UseSetting($"{prefix}:ClientSecret", "top-secret");
            }

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IHostedService>();

                // the first provider needs no network access, the second one is unreachable
                services.PostConfigure<OpenIdConnectOptions>("family", options => options.ConfigurationManager =
                    new StaticConfigurationManager<OpenIdConnectConfiguration>(
                        new OpenIdConnectConfiguration { AuthorizationEndpoint = "https://family.example.com/authorize", EndSessionEndpoint = "https://family.example.com/logout" }));
            });
        });
        this.client = this.CreateClient();
    }

    /// <summary>
    /// Stops the application.
    /// </summary>
    /// <returns>A task.</returns>
    [TearDown]
    public async Task TearDown()
    {
        this.client?.Dispose();
        if (this.factory is not null)
        {
            await this.factory.DisposeAsync();
        }

        await this.postgres.DisposeAsync();
        this.dataDirectory?.Delete(recursive: true);
    }

    /// <summary>
    /// Verifies local login, logout and the own role protection.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LocalLogin_Works_AndOwnRoleCannotBeChanged()
    {
        await AssertStatusAsync(this.client.GetAsync("/auth/me"), HttpStatusCode.Unauthorized);
        await this.SetupAdminAsync();

        await AssertStatusAsync(this.client.PostAsJsonAsync("/auth/login", new LoginDTO { Username = "admin", Password = "wrong" }), HttpStatusCode.Unauthorized);

        await this.LoginAdminAsync();
        var admin = await this.client.GetFromJsonAsync<AccountDTO>("/auth/me");
        Assert.That(admin!.Role, Is.EqualTo(AccountRoles.Admin));

        await AssertStatusAsync(this.SetRoleAsync(admin.Id, null), HttpStatusCode.BadRequest, "CannotChangeOwnRole");

        var logout = await AssertStatusAsync(this.client.PostAsync("/auth/logout", null), HttpStatusCode.OK);
        Assert.That((await logout.Content.ReadFromJsonAsync<LogoutDTO>())!.RedirectUrl, Is.Null);
        await AssertStatusAsync(this.client.GetAsync("/auth/me"), HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Verifies the provider list and the start of an external login.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Providers_AreListedWithoutSecrets_AndUsePublicRedirectUri()
    {
        var json = await this.client.GetStringAsync("/auth/providers");
        Assert.That(json, Is.EqualTo("[{\"name\":\"family\",\"displayName\":\"Login family\"},{\"name\":\"friends\",\"displayName\":\"Login friends\"}]"));

        var start = await this.client.GetAsync("/auth/providers/family/login");
        var query = QueryHelpers.ParseQuery(start.Headers.Location!.Query);
        Assert.That(query["redirect_uri"].ToString(), Is.EqualTo("https://books.example.com/api/signin-oidc/family"));

        await AssertStatusAsync(this.client.GetAsync("/auth/providers/unknown/login"), HttpStatusCode.NotFound);
        await AssertStatusAsync(this.client.GetAsync("/auth/providers/family/login?returnUrl=https://evil.example.com"), HttpStatusCode.BadRequest);
    }

    /// <summary>
    /// Verifies that external logins cannot block the administrator setup.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalLogin_IsRejectedBeforeSetup()
    {
        await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "1", "reader"), "SetupRequired");

        await this.SetupAdminAsync();
    }

    /// <summary>
    /// Verifies that a failed setup does not leave an account behind, which would block the setup.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Setup_IsRolledBack_WhenAssigningTheRoleFails()
    {
        await using var scope = this.factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<KapitelShelfDBContext>();
        await database.Roles.ExecuteDeleteAsync();

        var accounts = scope.ServiceProvider.GetRequiredService<IAccountsLogic>();
        Assert.ThrowsAsync<InvalidOperationException>(() => accounts.CreateAdminAsync("admin", Password, SetupCode));

        Assert.That(await database.Users.AnyAsync(), Is.False);
    }

    /// <summary>
    /// Verifies approval, role changes and that accounts are never linked by username.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalLogin_NeedsRole_AndIsNeverLinkedByUsername()
    {
        await this.SetupAdminAsync();
        var pending = await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "1", "reader"), "ApprovalPending");
        Assert.That(HasLoginCookie(pending), Is.False);

        // same username from another provider and same username as a local account
        await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("friends", "1", "reader"), "DuplicateUserName");
        await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "2", "admin"), "DuplicateUserName");

        await this.LoginAdminAsync();
        var accounts = await this.client.GetFromJsonAsync<List<AccountDTO>>("/accounts");
        Assert.That(accounts!.Select(x => (x.Username, x.Role, x.Provider)), Is.EqualTo(new (string, string?, string?)[]
        {
            ("admin", AccountRoles.Admin, null),
            ("reader", null, "family"),
        }));

        var reader = accounts![1].Id;
        await AssertStatusAsync(this.SetRoleAsync(reader, "Unknown"), HttpStatusCode.BadRequest);
        await AssertStatusAsync(this.SetRoleAsync(Guid.NewGuid(), AccountRoles.User), HttpStatusCode.NotFound);
        await AssertStatusAsync(this.SetRoleAsync(reader, AccountRoles.User), HttpStatusCode.NoContent);

        var approved = await AssertStatusAsync(this.ExternalLoginAsync("family", "1", "reader"), HttpStatusCode.Redirect);
        Assert.That(HasLoginCookie(approved), Is.True);

        using var readerClient = this.CreateClient();
        readerClient.DefaultRequestHeaders.Add("Cookie", approved.Headers.GetValues("Set-Cookie").Single(IsLoginCookie).Split(';')[0]);
        Assert.That((await readerClient.GetFromJsonAsync<AccountDTO>("/auth/me"))!.Username, Is.EqualTo("reader"));
        await AssertStatusAsync(readerClient.GetAsync("/accounts"), HttpStatusCode.Forbidden);

        var stamp = await this.GetSecurityStampAsync(reader);
        await this.SetRoleAsync(reader, null);
        Assert.That(await this.GetSecurityStampAsync(reader), Is.Not.EqualTo(stamp));
        await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "1", "reader"), "ApprovalPending");
    }

    /// <summary>
    /// Verifies that the logout of an external account also logs out of the provider, if it is reachable.
    /// </summary>
    /// <param name="provider">The provider.</param>
    /// <param name="isReachable">Whether the provider is reachable.</param>
    /// <returns>A task.</returns>
    [TestCase("family", true)]
    [TestCase("friends", false)]
    public async Task ExternalLogout_AlsoLogsOutOfProvider(string provider, bool isReachable)
    {
        await this.SetupAdminAsync();
        await this.ExternalLoginAsync(provider, "1", "reader");
        await this.LoginAdminAsync();
        var accounts = await this.client.GetFromJsonAsync<List<AccountDTO>>("/accounts");
        await this.SetRoleAsync(accounts!.Single(x => x.Username == "reader").Id, AccountRoles.User);

        var login = await this.ExternalLoginAsync(provider, "1", "reader");
        using var reader = this.CreateClient();
        reader.DefaultRequestHeaders.Add("Cookie", login.Headers.GetValues("Set-Cookie").Single(IsLoginCookie).Split(';')[0]);

        var response = await AssertStatusAsync(reader.PostAsync("/auth/logout", null), HttpStatusCode.OK);
        Assert.Multiple(() =>
        {
            Assert.That(response.Headers.GetValues("Set-Cookie"), Has.Some.StartsWith(".AspNetCore.Identity.Application=;"));
            Assert.That(response.Headers.Location, Is.Null);
        });

        var redirectUrl = (await response.Content.ReadFromJsonAsync<LogoutDTO>())!.RedirectUrl;
        if (!isReachable)
        {
            Assert.That(redirectUrl, Is.Null);
            return;
        }

        var query = QueryHelpers.ParseQuery(new Uri(redirectUrl!).Query);
        Assert.Multiple(() =>
        {
            Assert.That(redirectUrl, Does.StartWith("https://family.example.com/logout?"));
            Assert.That(query["id_token_hint"].ToString(), Is.EqualTo("the-id-token"));
            Assert.That(query["post_logout_redirect_uri"].ToString(), Is.EqualTo("https://books.example.com/api/signout-callback-oidc/family"));
        });

        // the provider returns to the api, which opens the login page
        var callback = await AssertStatusAsync(
            reader.GetAsync($"/signout-callback-oidc/family?state={Uri.EscapeDataString(query["state"].ToString())}"),
            HttpStatusCode.Redirect);
        Assert.That(callback.Headers.Location!.OriginalString, Is.EqualTo("/login"));
    }

    /// <summary>
    /// Verifies that the login only returns to local urls and the frontend.
    /// </summary>
    /// <param name="domain">The api domain.</param>
    /// <param name="frontendDomain">The optional frontend domain.</param>
    /// <param name="returnUrl">The return url.</param>
    /// <param name="expected">The url opened after the login, or null if the return url is rejected.</param>
    /// <returns>A task.</returns>
    [TestCase("http://localhost:5261", null, null, "http://localhost:5173")]
    [TestCase("http://localhost:5261", null, "http://localhost:5173/library", "http://localhost:5173/library")]
    [TestCase("http://localhost:5261", null, "http://localhost:5174/", null)]
    [TestCase("https://books.example.com/api", null, null, "/")]
    [TestCase("https://books.example.com/api", null, "/library", "/library")]
    [TestCase("https://books.example.com/api", null, "http://localhost:5173/", null)]
    [TestCase("https://api.example.com", "https://books.example.com", null, "https://books.example.com")]
    [TestCase("https://api.example.com", "https://books.example.com", "https://books.example.com/library", "https://books.example.com/library")]
    [TestCase("https://api.example.com", "https://books.example.com", "https://books.example.com.evil.com/", null)]
    [TestCase("https://api.example.com", "https://books.example.com", "https://books.example.com@evil.com/", null)]
    public async Task ReturnUrl_AllowsOnlyLocalUrlsAndFrontend(string domain, string? frontendDomain, string? returnUrl, string? expected)
    {
        await this.SetupAdminAsync();
        await this.ExternalLoginAsync("family", "1", "reader");
        await this.LoginAdminAsync();
        var accounts = await this.client.GetFromJsonAsync<List<AccountDTO>>("/accounts");
        await this.SetRoleAsync(accounts!.Single(x => x.Username == "reader").Id, AccountRoles.User);

        var original = this.factory;
        var loginPage = $"{frontendDomain ?? (new Uri(domain).IsLoopback ? "http://localhost:5173" : string.Empty)}/login";
        this.factory = original.WithWebHostBuilder(builder => builder
            .UseSetting("KapitelShelf:Domain", domain)
            .UseSetting("KapitelShelf:FrontendDomain", frontendDomain));
        try
        {
            using var browser = this.CreateClient();
            var query = returnUrl is null ? string.Empty : $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
            var status = expected is not null ? HttpStatusCode.Redirect : HttpStatusCode.BadRequest;
            await AssertStatusAsync(browser.GetAsync($"/auth/providers/family/login{query}"), status);

            var callback = await AssertStatusAsync(this.ExternalLoginAsync("family", "1", "reader", query), status);
            Assert.That(callback.Headers.Location?.OriginalString, Is.EqualTo(expected));

            // a failed login opens the login page of the frontend
            await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "2", "other"), "ApprovalPending", loginPage);
        }
        finally
        {
            this.factory = original;
        }
    }

    /// <summary>
    /// Verifies that only the frontend can send changes with the login cookie.
    /// </summary>
    /// <param name="origin">The origin header, or null to send none.</param>
    /// <param name="isTrusted">Whether the request is accepted.</param>
    /// <returns>A task.</returns>
    [TestCase(null, true)]
    [TestCase("https://books.example.com", true)]
    [TestCase(AppOrigin, true)]
    [TestCase("http://localhost", false)]
    [TestCase("https://evil.example.com", false)]
    [TestCase("http://books.example.com", false)]
    [TestCase("null", false)]
    public async Task Changes_AreRejected_FromOtherOrigins(string? origin, bool isTrusted)
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        using var anonymous = this.CreateClient();

        await AssertStatusAsync(SendAsync(this.client, HttpMethod.Get, "/auth/me", origin), HttpStatusCode.OK);
        await AssertStatusAsync(
            SendAsync(anonymous, HttpMethod.Post, "/auth/login", origin, new LoginDTO { Username = "admin", Password = Password }),
            isTrusted ? HttpStatusCode.NoContent : HttpStatusCode.Forbidden);
        await AssertStatusAsync(
            SendAsync(this.client, HttpMethod.Post, "/users", origin, new { username = "reader", color = "#ffffff" }),
            isTrusted ? HttpStatusCode.Created : HttpStatusCode.Forbidden);
        await AssertStatusAsync(
            SendAsync(this.client, HttpMethod.Post, "/auth/logout", origin),
            isTrusted ? HttpStatusCode.OK : HttpStatusCode.Forbidden);
    }

    /// <summary>
    /// Verifies that every endpoint requires a login, except for the ones listed here.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Endpoints_RequireLogin_UnlessPublic()
    {
        var endpoints = this.factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => (
                    Method: method,
                    Route: $"/{endpoint.RoutePattern.RawText!.TrimStart('/')}",
                    IsPublic: endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)))
            .ToList();

        Assert.That(endpoints.Where(x => x.IsPublic).Select(x => $"{x.Method} {x.Route}"), Is.EquivalentTo(PublicEndpoints));

        foreach (var (method, route, _) in endpoints.Where(x => !x.IsPublic))
        {
            var url = string.Join('/', route.Split('/').Select(x => x.StartsWith('{') ? $"{Guid.NewGuid()}" : x));
            var response = await SendAsync(this.client, new HttpMethod(method), url, null);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), $"{method} {route}");
        }
    }

    /// <summary>
    /// Verifies that the health checks work without a login.
    /// </summary>
    /// <param name="url">The url.</param>
    /// <returns>A task.</returns>
    [TestCase("/health/live")]
    [TestCase("/health/ready")]
    [TestCase("/health/startup")]
    public async Task HealthChecks_WorkWithoutLogin(string url) =>
        await AssertStatusAsync(this.client.GetAsync(url), HttpStatusCode.OK, "Healthy");

    /// <summary>
    /// Verifies that regular users can manage the library, but not the installation.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RegularUsers_CanManageLibrary_ButNotInstallation()
    {
        await this.SetupAdminAsync();
        await this.ExternalLoginAsync("family", "1", "reader");
        await this.LoginAdminAsync();
        var accounts = await this.client.GetFromJsonAsync<List<AccountDTO>>("/accounts");
        var readerId = accounts!.Single(x => x.Username == "reader").Id;
        await this.SetRoleAsync(readerId, AccountRoles.User);
        var login = await this.ExternalLoginAsync("family", "1", "reader");
        using var reader = this.CreateClient();
        reader.DefaultRequestHeaders.Add("Cookie", login.Headers.GetValues("Set-Cookie").Single(IsLoginCookie).Split(';')[0]);

        // manage the shared library
        var created = await AssertStatusAsync(reader.PostAsJsonAsync("/books", new { title = "Shared book", description = "Everyone can edit it" }), HttpStatusCode.Created);
        var book = await created.Content.ReadFromJsonAsync<JsonObject>();
        var bookUrl = $"/books/{book!["id"]}";
        await AssertStatusAsync(this.client.GetAsync(bookUrl), HttpStatusCode.OK, "Shared book");
        book["title"] = "Renamed book";
        await AssertStatusAsync(reader.PutAsJsonAsync(bookUrl, book), HttpStatusCode.NoContent);
        using (var cover = new MultipartFormDataContent())
        {
            var image = new ByteArrayContent([1, 2, 3]);
            image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            cover.Add(image, "coverFile", "cover.png");
            await AssertStatusAsync(reader.PostAsync($"{bookUrl}/cover", cover), HttpStatusCode.OK);
        }

        // the frontend can read the cover with the login cookie
        var download = await SendAsync(reader, HttpMethod.Get, $"{bookUrl}/cover", "https://books.example.com");
        Assert.Multiple(() =>
        {
            Assert.That(download.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(download.Headers.GetValues("Access-Control-Allow-Origin").Single(), Is.EqualTo("https://books.example.com"));
            Assert.That(download.Headers.Contains("Access-Control-Allow-Credentials"), Is.True);
        });
        await AssertStatusAsync(this.CreateClient().GetAsync($"{bookUrl}/cover"), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(reader.DeleteAsync(bookUrl), HttpStatusCode.NoContent);

        // read the settings, for example to know which features are enabled
        await AssertStatusAsync(reader.GetAsync("/settings"), HttpStatusCode.OK);

        // configure cloud storages, and view the tasks
        await AssertStatusAsync(reader.PutAsJsonAsync("/cloudstorage/configure?cloudType=0", new { oAuthClientId = "id" }), HttpStatusCode.NoContent);
        await AssertStatusAsync(reader.GetAsync("/tasks"), HttpStatusCode.OK);

        // administer the installation
        await AssertStatusAsync(reader.PutAsJsonAsync($"/settings/{Guid.NewGuid()}", true), HttpStatusCode.Forbidden);
        await AssertStatusAsync(reader.GetAsync("/accounts"), HttpStatusCode.Forbidden);
        await AssertStatusAsync(
            reader.PutAsJsonAsync($"/accounts/{readerId}/role", new SetAccountRoleDTO { Role = AccountRoles.Admin }),
            HttpStatusCode.Forbidden);

        await AssertStatusAsync(this.client.PutAsJsonAsync($"/settings/{Guid.NewGuid()}", true), HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies that only the frontend can read responses to requests with the login cookie.
    /// </summary>
    /// <param name="origin">The origin header.</param>
    /// <param name="allowedOrigin">The expected allowed origin.</param>
    /// <param name="allowsCredentials">Whether cookies are allowed.</param>
    /// <returns>A task.</returns>
    [TestCase("https://books.example.com", "https://books.example.com", true)]
    [TestCase(AppOrigin, AppOrigin, true)]
    [TestCase("https://evil.example.com", "*", false)]
    public async Task Cors_AllowsCredentialsOnlyForFrontend(string origin, string allowedOrigin, bool allowsCredentials)
    {
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/auth/login");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");

        foreach (var response in new[] { await this.client.SendAsync(preflight), await SendAsync(this.client, HttpMethod.Get, "/version", origin) })
        {
            Assert.Multiple(() =>
            {
                Assert.That(response.Headers.GetValues("Access-Control-Allow-Origin").Single(), Is.EqualTo(allowedOrigin));
                Assert.That(response.Headers.Contains("Access-Control-Allow-Credentials"), Is.EqualTo(allowsCredentials));
            });
        }
    }

    /// <summary>
    /// Verifies that administrators can create and edit local accounts, and regular users cannot.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Accounts_CanBeCreatedAndEdited_OnlyByAdmins()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();

        await AssertStatusAsync(this.CreateAccountAsync("reader", "short"), HttpStatusCode.BadRequest, "PasswordTooShort");
        await AssertStatusAsync(this.CreateAccountAsync("reader", Password, "Unknown"), HttpStatusCode.BadRequest);
        await AssertStatusAsync(this.CreateAccountAsync("reader"), HttpStatusCode.NoContent);
        await AssertStatusAsync(this.CreateAccountAsync("Reader"), HttpStatusCode.BadRequest, "DuplicateUserName");
        var id = await this.GetAccountIdAsync("reader");

        using var reader = this.CreateClient();
        await AssertStatusAsync(LoginAsync(reader, "reader"), HttpStatusCode.NoContent);
        foreach (var (method, url, body) in new (HttpMethod, string, object?)[]
        {
            (HttpMethod.Get, "/accounts", null),
            (HttpMethod.Post, "/accounts", new CreateAccountDTO { Username = "other", Password = Password, Role = AccountRoles.Admin }),
            (HttpMethod.Put, $"/accounts/{id}", new UpdateAccountDTO { Username = "other" }),
            (HttpMethod.Put, $"/accounts/{id}/role", new SetAccountRoleDTO { Role = AccountRoles.Admin }),
            (HttpMethod.Put, $"/accounts/{id}/disabled", new SetAccountDisabledDTO { Disabled = true }),
            (HttpMethod.Put, $"/accounts/{id}/password", new ResetPasswordDTO { NewPassword = NewPassword }),
            (HttpMethod.Delete, $"/accounts/{id}", null),
        })
        {
            await AssertStatusAsync(SendAsync(reader, method, url, null, body), HttpStatusCode.Forbidden);
        }

        await AssertStatusAsync(this.RenameAsync(id, "admin"), HttpStatusCode.BadRequest, "DuplicateUserName");
        await AssertStatusAsync(this.RenameAsync(Guid.NewGuid(), "other"), HttpStatusCode.NotFound);
        await AssertStatusAsync(this.RenameAsync(id, "bookworm"), HttpStatusCode.NoContent);
        await AssertStatusAsync(LoginAsync(reader, "reader"), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(LoginAsync(reader, "bookworm"), HttpStatusCode.NoContent);

        // the own session survives renaming the own account
        await AssertStatusAsync(this.RenameAsync(await this.GetAccountIdAsync("admin"), "boss"), HttpStatusCode.NoContent);
        await AssertStatusAsync(this.client.GetAsync("/auth/me"), HttpStatusCode.OK, "boss");
    }

    /// <summary>
    /// Verifies that disabling, demoting, resetting the password or deleting immediately ends the sessions of the account.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AccountChanges_InvalidateSessionsImmediately()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        await this.CreateAccountAsync("reader", role: AccountRoles.Admin);
        var id = await this.GetAccountIdAsync("reader");
        using var reader = this.CreateClient();

        async Task AssertEndsSessionAsync(Func<Task<HttpResponseMessage>> change, string password)
        {
            await AssertStatusAsync(LoginAsync(reader, "reader", password), HttpStatusCode.NoContent);
            await AssertStatusAsync(reader.GetAsync("/auth/me"), HttpStatusCode.OK);
            await AssertStatusAsync(change(), HttpStatusCode.NoContent);
            await AssertStatusAsync(reader.GetAsync("/auth/me"), HttpStatusCode.Unauthorized);
        }

        await AssertEndsSessionAsync(() => this.SetRoleAsync(id, AccountRoles.User), Password);
        await AssertEndsSessionAsync(() => this.SetDisabledAsync(id, true), Password);
        await AssertStatusAsync(LoginAsync(reader, "reader"), HttpStatusCode.Unauthorized);
        Assert.That((await this.GetAccountsAsync()).Single(x => x.Id == id).IsDisabled, Is.True);

        // neither failed logins nor a new password enable the account
        for (var index = 0; index < 6; index++)
        {
            await LoginAsync(reader, "reader", "wrong");
        }

        await AssertStatusAsync(this.ResetPasswordAsync(id, Password), HttpStatusCode.NoContent);
        await AssertStatusAsync(LoginAsync(reader, "reader"), HttpStatusCode.Unauthorized);

        await AssertStatusAsync(this.SetDisabledAsync(id, false), HttpStatusCode.NoContent);
        await AssertStatusAsync(this.client.PutAsJsonAsync($"/accounts/{id}/disabled", new { }), HttpStatusCode.BadRequest);

        // an invalid password keeps the old one, a valid one also ends the lockout
        await AssertStatusAsync(this.ResetPasswordAsync(id, "short"), HttpStatusCode.BadRequest, "PasswordTooShort");
        await AssertEndsSessionAsync(() => this.ResetPasswordAsync(id, NewPassword), Password);
        for (var index = 0; index < 5; index++)
        {
            await LoginAsync(reader, "reader", "wrong");
        }

        await AssertStatusAsync(LoginAsync(reader, "reader", NewPassword), HttpStatusCode.Unauthorized);
        Assert.That((await this.GetAccountsAsync()).Single(x => x.Id == id).IsDisabled, Is.False);
        await AssertStatusAsync(this.ResetPasswordAsync(id, NewPassword), HttpStatusCode.NoContent);

        await AssertEndsSessionAsync(() => this.client.DeleteAsync($"/accounts/{id}"), NewPassword);
        await AssertStatusAsync(LoginAsync(reader, "reader", NewPassword), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(this.client.DeleteAsync($"/accounts/{id}"), HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Verifies that a valid session does not issue new cookies, which could undo a logout.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ValidSession_IsNotRenewedOnEveryRequest()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();

        var response = await AssertStatusAsync(this.client.GetAsync("/auth/me"), HttpStatusCode.OK);
        Assert.That(HasLoginCookie(response), Is.False);
    }

    /// <summary>
    /// Verifies that administrators cannot lock themselves out.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task OwnAccount_CannotBeDisabledDeletedOrReset()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        var id = await this.GetAccountIdAsync("admin");

        await AssertStatusAsync(this.SetDisabledAsync(id, true), HttpStatusCode.BadRequest, "CannotDisableOwnAccount");
        await AssertStatusAsync(this.client.DeleteAsync($"/accounts/{id}"), HttpStatusCode.BadRequest, "CannotDeleteOwnAccount");
        await AssertStatusAsync(this.ResetPasswordAsync(id, NewPassword), HttpStatusCode.BadRequest, "CannotResetOwnPassword");
        await AssertStatusAsync(this.client.GetAsync("/auth/me"), HttpStatusCode.OK);
    }

    /// <summary>
    /// Verifies that the last active administrator is kept, even when administrators remove each other at the same time.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns>A task.</returns>
    [TestCase("demote")]
    [TestCase("disable")]
    [TestCase("delete")]
    public async Task LastActiveAdministrator_CannotBeRemoved(string action)
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        await this.CreateAccountAsync("second", role: AccountRoles.Admin);
        await this.CreateAccountAsync("disabled", role: AccountRoles.Admin);
        await this.SetDisabledAsync(await this.GetAccountIdAsync("disabled"), true);
        var ids = new[] { await this.GetAccountIdAsync("admin"), await this.GetAccountIdAsync("second") };

        // both requests passed the authorization already
        async Task<IdentityResult> RemoveAsync(Guid actor, Guid target)
        {
            await using var scope = this.factory.Services.CreateAsyncScope();
            var accounts = scope.ServiceProvider.GetRequiredService<IAccountsLogic>();
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, $"{actor}")], "test"));
            return action switch
            {
                "demote" => await accounts.SetRoleAsync(principal, target, AccountRoles.User),
                "disable" => await accounts.SetDisabledAsync(principal, target, true),
                _ => await accounts.DeleteAccountAsync(principal, target),
            };
        }

        var results = await Task.WhenAll(RemoveAsync(ids[0], ids[1]), RemoveAsync(ids[1], ids[0]));

        // exactly one of them succeeds
        Assert.That(results.Select(x => x.Errors.FirstOrDefault()?.Code), Is.EquivalentTo(new[] { null, "LastAdministrator" }));
    }

    /// <summary>
    /// Verifies that users can change their own password with the current one, which ends their other sessions.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task OwnPassword_CanBeChanged_WithCurrentPassword()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        await this.CreateAccountAsync("reader");
        using var reader = this.CreateClient();
        using var otherDevice = this.CreateClient();
        await LoginAsync(reader, "reader");
        await LoginAsync(otherDevice, "reader");

        Task<HttpResponseMessage> ChangeAsync(string current, string next) =>
            reader.PutAsJsonAsync("/auth/password", new ChangePasswordDTO { CurrentPassword = current, NewPassword = next });

        await AssertStatusAsync(ChangeAsync("wrong", NewPassword), HttpStatusCode.BadRequest, "PasswordMismatch");
        await AssertStatusAsync(ChangeAsync(Password, "short"), HttpStatusCode.BadRequest, "PasswordTooShort");
        await AssertStatusAsync(otherDevice.GetAsync("/auth/me"), HttpStatusCode.OK);

        await AssertStatusAsync(ChangeAsync(Password, NewPassword), HttpStatusCode.NoContent);
        await AssertStatusAsync(reader.GetAsync("/auth/me"), HttpStatusCode.OK);
        await AssertStatusAsync(otherDevice.GetAsync("/auth/me"), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(LoginAsync(otherDevice, "reader"), HttpStatusCode.Unauthorized);
        await AssertStatusAsync(LoginAsync(otherDevice, "reader", NewPassword), HttpStatusCode.NoContent);

        // guessing the password with an open session locks the account
        for (var index = 0; index < 5; index++)
        {
            await ChangeAsync("wrong", Password);
        }

        await AssertStatusAsync(ChangeAsync(NewPassword, Password), HttpStatusCode.BadRequest, "PasswordMismatch");
    }

    /// <summary>
    /// Verifies that a new external account notifies all profiles once.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task NewExternalAccount_NotifiesAboutApproval()
    {
        await this.SetupAdminAsync();
        await this.LoginAdminAsync();
        var created = await this.client.PostAsJsonAsync("/users", new { username = "profile", color = "#ffffff" });
        var profile = await created.Content.ReadFromJsonAsync<JsonObject>();

        async Task<List<NotificationDto>> GetNotificationsAsync() =>
            (await this.client.GetFromJsonAsync<List<NotificationDto>>($"/notifications?userId={profile!["id"]}"))!;

        // notifications are sent in the background
        await this.ExternalLoginAsync("family", "1", "reader");
        Assert.That(GetNotificationsAsync, Has.Count.EqualTo(1).After(5000, 50));
        var notification = (await GetNotificationsAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(notification.Title, Is.EqualTo("New account waiting for approval"));
            Assert.That(notification.Message, Does.Contain("'reader' logged in with Login family"));
        });

        // neither another try nor a rejected account notifies again, the next new account is grouped
        await this.ExternalLoginAsync("family", "1", "reader");
        await this.ExternalLoginAsync("friends", "1", "reader");
        await this.ExternalLoginAsync("family", "2", "other");
        Assert.That(async () => (await GetNotificationsAsync()).Single().Children.Count, Is.EqualTo(1).After(5000, 50));
        Assert.That((await GetNotificationsAsync()).Single().Children.Single().Message, Does.Contain("'other'"));
    }

    /// <summary>
    /// Verifies that disabled external accounts cannot log in, and that external accounts get no local password or username.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalAccount_CanBeDisabled_ButNotRenamedOrGivenPassword()
    {
        await this.SetupAdminAsync();
        await this.ExternalLoginAsync("family", "1", "reader");
        await this.LoginAdminAsync();
        var id = await this.GetAccountIdAsync("reader");
        await this.SetRoleAsync(id, AccountRoles.User);

        await AssertStatusAsync(this.ResetPasswordAsync(id, NewPassword), HttpStatusCode.BadRequest, "NoLocalPassword");
        await AssertStatusAsync(this.RenameAsync(id, "bookworm"), HttpStatusCode.BadRequest, "ExternalUsername");
        var login = await AssertStatusAsync(this.ExternalLoginAsync("family", "1", "reader"), HttpStatusCode.Redirect);
        using var reader = this.CreateClient();
        reader.DefaultRequestHeaders.Add("Cookie", login.Headers.GetValues("Set-Cookie").Single(IsLoginCookie).Split(';')[0]);
        await AssertStatusAsync(
            reader.PutAsJsonAsync("/auth/password", new ChangePasswordDTO { CurrentPassword = Password, NewPassword = NewPassword }),
            HttpStatusCode.BadRequest,
            "NoLocalPassword");

        await AssertStatusAsync(this.SetDisabledAsync(id, true), HttpStatusCode.NoContent);
        await AssertStatusAsync(reader.GetAsync("/auth/me"), HttpStatusCode.Unauthorized);
        var rejected = await AssertExternalLoginFailedAsync(this.ExternalLoginAsync("family", "1", "reader"), "AccountDisabled");
        Assert.That(HasLoginCookie(rejected), Is.False);
    }

    /// <summary>
    /// Verifies that the login is remembered, and that only the mobile app gets a cross-site cookie.
    /// </summary>
    /// <param name="origin">The origin header.</param>
    /// <param name="sameSite">The expected same site mode.</param>
    /// <returns>A task.</returns>
    [TestCase("https://books.example.com", "samesite=lax")]
    [TestCase(AppOrigin, "samesite=none")]
    public async Task LocalLogin_IsRemembered(string origin, string sameSite)
    {
        await this.SetupAdminAsync();

        var login = await SendAsync(this.client, HttpMethod.Post, "/auth/login", origin, new LoginDTO { Username = "admin", Password = Password });
        AssertIsRemembered(login, sameSite);

        // changing the own password renews the cookie
        var changed = await SendAsync(this.client, HttpMethod.Put, "/auth/password", origin, new ChangePasswordDTO { CurrentPassword = Password, NewPassword = NewPassword });
        AssertIsRemembered(changed, sameSite);

        // the cookie can only be deleted with the same mode
        var logout = await SendAsync(this.client, HttpMethod.Post, "/auth/logout", origin);
        Assert.That(
            logout.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith(".AspNetCore.Identity.Application=;", StringComparison.Ordinal)),
            Does.Contain("expires=Thu, 01 Jan 1970").And.Contain(sameSite));
    }

    /// <summary>
    /// Verifies that external logins on the web are remembered.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalLogin_IsRemembered()
    {
        await this.CreateExternalReaderAsync();

        AssertIsRemembered(await this.ExternalLoginAsync("family", "1", "reader"), "samesite=lax");
    }

    /// <summary>
    /// Verifies that an external login of the mobile app returns to it, and can only be completed once by the same app.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalLogin_ReturnsToApp_AndIsCompletedThere()
    {
        await this.CreateExternalReaderAsync();
        using var app = this.CreateClient();

        // the browser itself is not logged in
        var callback = await this.ExternalAppLoginAsync("1", "reader");
        Assert.That(HasLoginCookie(callback), Is.False);
        var code = GetAppLoginCode(callback);

        var login = await AssertStatusAsync(CompleteAppLoginAsync(app, code), HttpStatusCode.NoContent);
        AssertIsRemembered(login, "samesite=none");
        await AssertStatusAsync(app.GetAsync("/auth/me"), HttpStatusCode.OK, "reader");
        await AssertStatusAsync(CompleteAppLoginAsync(app, code), HttpStatusCode.Unauthorized, "ExternalLoginFailed");

        // an intercepted code is useless, and does not work for the app afterwards
        code = GetAppLoginCode(await this.ExternalAppLoginAsync("1", "reader"));
        await AssertStatusAsync(CompleteAppLoginAsync(app, code, "wrong"), HttpStatusCode.Unauthorized, "ExternalLoginFailed");
        await AssertStatusAsync(CompleteAppLoginAsync(app, code), HttpStatusCode.Unauthorized, "ExternalLoginFailed");

        // the provider returns to the app after the logout
        var logout = await SendAsync(app, HttpMethod.Post, "/auth/logout", AppOrigin);
        var query = QueryHelpers.ParseQuery(new Uri((await logout.Content.ReadFromJsonAsync<LogoutDTO>())!.RedirectUrl!).Query);
        var loggedOut = await app.GetAsync($"/signout-callback-oidc/family?state={Uri.EscapeDataString(query["state"].ToString())}");
        Assert.That(loggedOut.Headers.Location!.OriginalString, Is.EqualTo("kapitelshelf://auth/callback"));
    }

    /// <summary>
    /// Verifies that the mobile app gets the same errors as the web.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ExternalLogin_InApp_ExplainsErrors()
    {
        var id = await this.CreateExternalReaderAsync();
        using var app = this.CreateClient();

        var pending = GetAppLoginCode(await this.ExternalAppLoginAsync("2", "other"));
        await AssertStatusAsync(CompleteAppLoginAsync(app, pending), HttpStatusCode.Unauthorized, "ApprovalPending");

        await this.SetDisabledAsync(id, true);
        var disabled = GetAppLoginCode(await this.ExternalAppLoginAsync("1", "reader"));
        await AssertStatusAsync(CompleteAppLoginAsync(app, disabled), HttpStatusCode.Unauthorized, "AccountDisabled");
    }

    /// <summary>
    /// Verifies that a login that was cancelled at the provider returns to where it was started.
    /// </summary>
    /// <param name="query">The query of the login.</param>
    /// <param name="expected">The url opened afterwards.</param>
    /// <returns>A task.</returns>
    [TestCase("", "/login?error=ExternalLoginFailed")]
    [TestCase("?appChallenge=abc", "kapitelshelf://auth/callback?error=ExternalLoginFailed")]
    public async Task CancelledExternalLogin_ReturnsToOrigin(string query, string expected)
    {
        var start = await AssertStatusAsync(this.client.GetAsync($"/auth/providers/family/login{query}"), HttpStatusCode.Redirect);
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        var correlation = start.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith(".AspNetCore.Correlation.", StringComparison.Ordinal)).Split(';')[0];

        using var browser = this.CreateClient();
        browser.DefaultRequestHeaders.Add("Cookie", correlation);
        var denied = await AssertStatusAsync(
            browser.GetAsync($"/signin-oidc/family?error=access_denied&state={Uri.EscapeDataString(state)}"),
            HttpStatusCode.Redirect);

        // the ingress strips the path prefix
        var callback = await browser.GetAsync(denied.Headers.Location!.OriginalString.Replace("/api/", "/", StringComparison.Ordinal));
        Assert.That(callback.Headers.Location!.OriginalString, Is.EqualTo(expected));
    }

    private static void AssertIsRemembered(HttpResponseMessage response, string sameSite)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Single(IsLoginCookie);
        var expires = cookie.Split("; ").Single(x => x.StartsWith("expires=", StringComparison.Ordinal))["expires=".Length..];
        Assert.Multiple(() =>
        {
            Assert.That(DateTimeOffset.Parse(expires, CultureInfo.InvariantCulture), Is.EqualTo(DateTimeOffset.UtcNow.AddDays(14)).Within(TimeSpan.FromMinutes(5)));
            Assert.That(cookie, Does.Contain(sameSite).And.Contain("secure").And.Contain("httponly"));
        });
    }

    private static string GetAppLoginCode(HttpResponseMessage callback)
    {
        const string prefix = "kapitelshelf://auth/callback?code=";
        Assert.That(callback.Headers.Location?.OriginalString, Does.StartWith(prefix));
        return callback.Headers.Location!.OriginalString[prefix.Length..];
    }

    private static Task<HttpResponseMessage> CompleteAppLoginAsync(HttpClient client, string code, string verifier = AppVerifier) =>
        SendAsync(client, HttpMethod.Post, "/auth/app-login", AppOrigin, new CompleteAppLoginDTO { Code = code, Verifier = verifier });

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string? origin, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) };
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> AssertStatusAsync(Task<HttpResponseMessage> request, HttpStatusCode status, string content = "")
    {
        var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(status), body);
            Assert.That(body, Does.Contain(content));
        });
        return response;
    }

    private static async Task<HttpResponseMessage> AssertExternalLoginFailedAsync(Task<HttpResponseMessage> request, string error, string loginPage = "/login")
    {
        var response = await AssertStatusAsync(request, HttpStatusCode.Redirect);
        Assert.That(response.Headers.Location?.OriginalString, Is.EqualTo($"{loginPage}?error={error}"));
        return response;
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password = Password) =>
        client.PostAsJsonAsync("/auth/login", new LoginDTO { Username = username, Password = password });

    // a deleted cookie has an empty value
    private static bool IsLoginCookie(string cookie) => cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal)
        && !cookie.StartsWith(".AspNetCore.Identity.Application=;", StringComparison.Ordinal);

    private static bool HasLoginCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(IsLoginCookie);

    // The ingress strips the path prefix, so the cookie container must not see the public cookie path.
    private HttpClient CreateClient() => this.factory.CreateDefaultClient(new Uri("https://books.example.com"), new CookieHandler());

    private Task<HttpResponseMessage> ExternalAppLoginAsync(string subject, string username) =>
        this.ExternalLoginAsync("family", subject, username, $"?appChallenge={Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(AppVerifier)))}");

    private async Task<Guid> CreateExternalReaderAsync()
    {
        await this.SetupAdminAsync();
        await this.ExternalLoginAsync("family", "1", "reader");
        await this.LoginAdminAsync();
        var id = await this.GetAccountIdAsync("reader");
        await this.SetRoleAsync(id, AccountRoles.User);
        return id;
    }

    private async Task SetupAdminAsync()
    {
        await AssertStatusAsync(this.client.PostAsJsonAsync("/setup", new SetupDTO { Username = "admin", Password = Password, Code = SetupCode }), HttpStatusCode.NoContent);
    }

    private async Task LoginAdminAsync()
    {
        await AssertStatusAsync(this.client.PostAsJsonAsync("/auth/login", new LoginDTO { Username = "admin", Password = Password }), HttpStatusCode.NoContent);
    }

    private Task<HttpResponseMessage> SetRoleAsync(Guid accountId, string? role) =>
        this.client.PutAsJsonAsync($"/accounts/{accountId}/role", new SetAccountRoleDTO { Role = role });

    private Task<HttpResponseMessage> CreateAccountAsync(string username, string password = Password, string role = AccountRoles.User) =>
        this.client.PostAsJsonAsync("/accounts", new CreateAccountDTO { Username = username, Password = password, Role = role });

    private Task<HttpResponseMessage> RenameAsync(Guid accountId, string username) =>
        this.client.PutAsJsonAsync($"/accounts/{accountId}", new UpdateAccountDTO { Username = username });

    private Task<HttpResponseMessage> SetDisabledAsync(Guid accountId, bool disabled) =>
        this.client.PutAsJsonAsync($"/accounts/{accountId}/disabled", new SetAccountDisabledDTO { Disabled = disabled });

    private Task<HttpResponseMessage> ResetPasswordAsync(Guid accountId, string password) =>
        this.client.PutAsJsonAsync($"/accounts/{accountId}/password", new ResetPasswordDTO { NewPassword = password });

    private async Task<List<AccountDTO>> GetAccountsAsync() => (await this.client.GetFromJsonAsync<List<AccountDTO>>("/accounts"))!;

    private async Task<Guid> GetAccountIdAsync(string username) => (await this.GetAccountsAsync()).Single(x => x.Username == username).Id;

    private async Task<string?> GetSecurityStampAsync(Guid accountId)
    {
        await using var scope = this.factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<KapitelShelfDBContext>();
        return await database.Users.Where(x => x.Id == accountId).Select(x => x.SecurityStamp).SingleAsync();
    }

    /// <summary>
    /// Completes an external login with the external cookie that the OpenID Connect handler issues.
    /// </summary>
    private async Task<HttpResponseMessage> ExternalLoginAsync(string provider, string subject, string username, string query = "")
    {
        await using var scope = this.factory.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, subject), new Claim("preferred_username", username)], provider);
        var properties = new AuthenticationProperties { Items = { ["LoginProvider"] = provider } };
        properties.StoreTokens([new AuthenticationToken { Name = "id_token", Value = "the-id-token" }]);
        await context.SignInAsync(IdentityConstants.ExternalScheme, new ClaimsPrincipal(identity), properties);

        using var external = this.CreateClient();
        external.DefaultRequestHeaders.Add("Cookie", context.Response.Headers.SetCookie.Single()!.Split(';')[0]);
        return await external.GetAsync($"/auth/external-callback{query}");
    }

    private sealed class CookieHandler : DelegatingHandler
    {
        private string? cookie;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (this.cookie is not null)
            {
                request.Headers.Add("Cookie", this.cookie);
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                this.cookie = cookies.FirstOrDefault(x => x.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal))?.Split(';')[0] ?? this.cookie;
            }

            return response;
        }
    }
}
