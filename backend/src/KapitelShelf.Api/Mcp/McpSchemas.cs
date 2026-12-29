// <copyright file="McpSchemas.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;

namespace KapitelShelf.Api.Mcp;

/// <summary>
/// Makes the schemas of the MCP tools work with more clients.
/// </summary>
public static class McpSchemas
{
    /// <summary>
    /// Describe nullable values as optional values with a single type, because some clients reject <c>["string", "null"]</c>.
    /// This is correct, because results leave out null values, and arguments can be left out.
    /// </summary>
    /// <param name="tool">The tool.</param>
    public static void RemoveNullTypes(Tool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        tool.InputSchema = RemoveNullTypes(tool.InputSchema);
        if (tool.OutputSchema is not null)
        {
            tool.OutputSchema = RemoveNullTypes(tool.OutputSchema.Value);
        }
    }

    private static JsonElement RemoveNullTypes(JsonElement schema)
    {
        var node = JsonSerializer.SerializeToNode(schema);
        RemoveNullTypes(node);
        return JsonSerializer.SerializeToElement(node);
    }

    private static void RemoveNullTypes(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                RemoveNullTypes(item);
            }
        }
        else if (node is JsonObject schema)
        {
            if (schema["type"] is JsonArray types)
            {
                var remaining = types.Select(x => x!.GetValue<string>()).Where(x => x != "null").ToList();
                if (remaining.Count == 1)
                {
                    schema["type"] = remaining[0];

                    // null does not match the type anymore
                    if (schema.TryGetPropertyValue("default", out var defaultValue) && defaultValue is null)
                    {
                        schema.Remove("default");
                    }
                }
            }

            foreach (var property in schema.ToList())
            {
                RemoveNullTypes(property.Value);
            }
        }
    }
}
