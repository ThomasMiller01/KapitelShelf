// <copyright file="McpFilters.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Security.Claims;
using System.Text.Json;
using KapitelShelf.Api.Logic.Interfaces;
using KapitelShelf.Api.Mcp.Tools;
using KapitelShelf.Api.Resources;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// Filters for the requests of MCP clients.
/// </summary>
public static class McpFilters
{
    // short, because the tools can change with an update
    private static readonly TimeSpan ToolsTimeToLive = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Return the tools in a stable order, and let clients cache them. This also allows AI providers to cache the prompt.
    /// </summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The handler.</returns>
    public static McpRequestHandler<ListToolsRequestParams, ListToolsResult> MakeToolsCacheable(McpRequestHandler<ListToolsRequestParams, ListToolsResult> next) => async (request, cancellationToken) =>
    {
        var result = await next(request, cancellationToken);
        result.Tools = [.. result.Tools.OrderBy(x => x.Name, StringComparer.Ordinal)];
        result.TimeToLive = ToolsTimeToLive;
        result.CacheScope = CacheScope.Private;
        return result;
    };

    /// <summary>
    /// Only show the tools that work with the token of the client and the settings.
    /// </summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The handler.</returns>
    public static McpRequestHandler<ListToolsRequestParams, ListToolsResult> HideForbiddenTools(McpRequestHandler<ListToolsRequestParams, ListToolsResult> next) => async (request, cancellationToken) =>
    {
        var result = await next(request, cancellationToken);
        var allowDeletes = await AreDeletesAllowedAsync(request.Services);
        result.Tools = [.. result.Tools.Where(x => IsAllowed(x, request.User) && (allowDeletes || !IsDelete(x)))];
        return result;
    };

    /// <summary>
    /// Reject tools that change data if the token is read-only, and tools that delete data if an administrator did not allow it.
    /// </summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> RejectForbiddenTools(McpRequestHandler<CallToolRequestParams, CallToolResult> next) => async (request, cancellationToken) =>
    {
        if (request.MatchedPrimitive is McpServerTool tool)
        {
            if (!IsAllowed(tool.ProtocolTool, request.User))
            {
                throw new McpException("The access token is read-only. To change data, the user has to create a token with read and write access in the KapitelShelf settings.");
            }

            if (IsDelete(tool.ProtocolTool) && !await AreDeletesAllowedAsync(request.Services))
            {
                throw new McpException("Deleting is turned off. An administrator can allow it in the MCP settings of KapitelShelf.");
            }
        }

        return await next(request, cancellationToken);
    };

    /// <summary>
    /// Explain invalid arguments, so that an assistant can correct them. By default, unknown arguments are ignored
    /// and the other errors do not mention the arguments.
    /// </summary>
    /// <param name="next">The next handler.</param>
    /// <returns>The handler.</returns>
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> ExplainInvalidArguments(McpRequestHandler<CallToolRequestParams, CallToolResult> next) => async (request, cancellationToken) =>
    {
        if (request.MatchedPrimitive is McpServerTool tool)
        {
            ValidateArgumentNames(tool.ProtocolTool, request.Params?.Arguments?.Keys ?? []);
        }

        try
        {
            return await next(request, cancellationToken);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            var path = ex is JsonException { Path: { Length: > 1 } jsonPath } ? $" at '{jsonPath}'" : string.Empty;
            throw new McpException($"The arguments are not valid{path}. Check the types and allowed values in the input schema of '{request.Params?.Name}'.", ex);
        }
    };

    // tools count as changing data, unless they say otherwise
    private static bool IsAllowed(Tool tool, ClaimsPrincipal? user) =>
        tool.Annotations?.ReadOnlyHint == true || AccessTokenAuthenticationHandler.CanWrite(user);

    private static bool IsDelete(Tool tool) => tool.Name == DeleteTools.DeleteItemsName;

    private static async Task<bool> AreDeletesAllowedAsync(IServiceProvider? services)
    {
        var settings = services!.GetRequiredService<IDynamicSettingsManager>();
        return (await settings.GetAsync<bool>(StaticConstants.DynamicSettingMcpAllowDeletes)).Value;
    }

    private static void ValidateArgumentNames(Tool tool, ICollection<string> arguments)
    {
        var known = tool.InputSchema.TryGetProperty("properties", out var properties)
            ? properties.EnumerateObject().Select(x => x.Name).ToList()
            : [];
        var required = tool.InputSchema.TryGetProperty("required", out var names)
            ? names.EnumerateArray().Select(x => x.GetString()!).ToList()
            : [];

        var unknown = arguments.Except(known).ToList();
        if (unknown.Count > 0)
        {
            throw new McpException($"Unknown arguments: {string.Join(", ", unknown)}. '{tool.Name}' accepts: {string.Join(", ", known)}.");
        }

        var missing = required.Except(arguments).ToList();
        if (missing.Count > 0)
        {
            throw new McpException($"Missing arguments: {string.Join(", ", missing)}.");
        }
    }
}
