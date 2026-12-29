// <copyright file="McpFilters.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json;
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
            throw new McpException($"The arguments are not valid. Check the types and allowed values in the input schema of '{request.Params?.Name}'.", ex);
        }
    };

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
