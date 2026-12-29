// <copyright file="McpExtensions.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Resources;
using Microsoft.AspNetCore.Authentication;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// MCP server extensions.
/// </summary>
public static class McpExtensions
{
    private const string Endpoint = "/mcp";

    /// <summary>
    /// Add the MCP server and the authentication with access tokens.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <returns>The same service collection, to allow chaining.</returns>
    public static IServiceCollection AddKapitelShelfMcp(this IServiceCollection services)
    {
        // not the default scheme, so access tokens are only accepted by endpoints that ask for them
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, AccessTokenAuthenticationHandler>(AccessTokenAuthenticationHandler.SchemeName, null);

        // no sessions, so revoking a token or turning the server off applies to the next request
        services.AddMcpServer()
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<LibraryTools>()
            .WithRequestFilters(filters => filters.AddCallToolFilter(ExplainInvalidArguments));

        return services;
    }

    /// <summary>
    /// Reject MCP requests while the server is turned off. Must run after the authorization, so that only
    /// clients with a valid token learn about it.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The same application builder, to allow chaining.</returns>
    public static IApplicationBuilder UseMcpSetting(this IApplicationBuilder app) => app.UseWhen(
        context => context.Request.Path.StartsWithSegments(Endpoint),
        mcp => mcp.Use(async (context, next) =>
        {
            var settings = context.RequestServices.GetRequiredService<IDynamicSettingsManager>();
            if ((await settings.GetAsync<bool>(StaticConstants.DynamicSettingMcpEnabled)).Value)
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("The MCP server is turned off in the KapitelShelf settings.");
        }));

    /// <summary>
    /// Map the MCP endpoint. It only accepts access tokens, not the login cookie.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    public static void MapKapitelShelfMcp(this IEndpointRouteBuilder endpoints) => endpoints
        .MapMcp(Endpoint)
        .RequireAuthorization(policy => policy
            .AddAuthenticationSchemes(AccessTokenAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser());

    // the default error does not mention that the arguments are the problem
    private static McpRequestHandler<CallToolRequestParams, CallToolResult> ExplainInvalidArguments(McpRequestHandler<CallToolRequestParams, CallToolResult> next) => async (request, cancellationToken) =>
    {
        try
        {
            return await next(request, cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            throw new McpException($"The arguments are not valid. Check the names, types and allowed values in the input schema of '{request.Params?.Name}'.", ex);
        }
    };
}
