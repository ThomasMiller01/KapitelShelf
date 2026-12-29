// <copyright file="DeleteTools.cs" company="KapitelShelf">
// Copyright (c) KapitelShelf. All rights reserved.
// </copyright>

using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using KapitelShelf.Api.DTOs.Mcp;
using KapitelShelf.Api.Extensions;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace KapitelShelf.Api.Mcp.Tools;

/// <summary>
/// The MCP tools to delete data. They only work if an administrator turned them on, see <see cref="McpFilters"/>.
/// </summary>
/// <param name="deleter">The library deleter.</param>
[McpServerToolType]
public class DeleteTools(LibraryDeleter deleter)
{
    /// <summary>
    /// The name of the tool that deletes data.
    /// </summary>
    public const string DeleteItemsName = "delete_items";

    private const string ConfirmationInput = "confirmation";
    private const string ConfirmProperty = "confirm";
    private const int MaxShownNames = 20;
    private const int MaxShownNameLength = 100;

    private readonly LibraryDeleter deleter = deleter;

    /// <summary>
    /// Delete items after the user confirmed it.
    /// </summary>
    /// <param name="user">The authenticated client.</param>
    /// <param name="context">The request.</param>
    /// <param name="type">The type.</param>
    /// <param name="ids">The ids.</param>
    /// <param name="confirmationCode">The code of the first call.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = DeleteItemsName, Title = "Delete books, series, shelves and more", ReadOnly = false, Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Permanently delete up to 100 books, series, authors, categories, tags or own shelves. Deleting a book also deletes its files, and deleting a series deletes all its books. The books of deleted authors, categories, tags and shelves are kept. Only use it if the user asked to delete something. The user has to confirm it: either the client asks them, or the first call deletes nothing and returns a confirmationCode. Then show the user what would be deleted, wait for their answer, and only if they agree, call it again with the same ids and the code.")]
    public async Task<McpDeleteResultDTO> DeleteItems(
        ClaimsPrincipal user,
        RequestContext<CallToolRequestParams> context,
        [Description("What to delete.")] McpDeleteTypeDTO type,
        [Description("The ids of the items to delete.")] string[] ids,
        [Description("The code from the first call. Never pass it before the user agreed in their own message.")] string? confirmationCode = null)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(context);

        var itemIds = LibraryTools.ParseIds(ids, nameof(ids));
        OrganizeTools.ValidateCount(itemIds.Count, nameof(ids));

        var profileId = LibraryTools.GetProfileId(user);
        var tokenId = user.FindFirstValue(AccessTokenAuthenticationHandler.TokenClaim)!;
        var deletion = await this.deleter.PrepareAsync(type, itemIds, profileId);

        // The assistant cannot answer the dialog itself, so prefer it over the code.
        if (context.Server.IsMrtrSupported && context.Server.ClientCapabilities?.Elicitation is not null)
        {
            if (context.Params?.RequestState is not { } state || context.Params.InputResponses is not { } responses)
            {
                throw this.AskUser(deletion, tokenId);
            }

            if (!IsAccepted(responses))
            {
                return ToResult(deletion, false, "The user declined. Nothing was deleted. Do not try it again unless the user asks for it.");
            }

            if (!this.deleter.IsConfirmed(deletion, tokenId, inDialog: true, state))
            {
                throw this.AskUser(deletion, tokenId);
            }
        }
        else if (string.IsNullOrWhiteSpace(confirmationCode) || !this.deleter.IsConfirmed(deletion, tokenId, inDialog: false, confirmationCode.Trim()))
        {
            var message = string.IsNullOrWhiteSpace(confirmationCode)
                ? "Nothing was deleted yet."
                : "Nothing was deleted, because the code is not valid for these items, expired, or the items changed.";
            var result = ToResult(deletion, false, $"{message} Show the user what would be deleted and ask them to confirm. {Describe(deletion)}");
            return result with { ConfirmationCode = this.deleter.RequestConfirmation(deletion, tokenId, inDialog: false) };
        }

        await this.deleter.DeleteAsync(deletion, profileId);
        return ToResult(deletion, true, "The items were deleted.");
    }

    private static bool IsAccepted(IDictionary<string, InputResponse> responses) =>
        responses.TryGetValue(ConfirmationInput, out var response)
        && response.Deserialize(InputResponse.ElicitResultJsonTypeInfo) is { IsAccepted: true } result
        && result.Content?.TryGetValue(ConfirmProperty, out var confirm) == true
        && confirm.ValueKind == JsonValueKind.True;

    private static McpDeleteResultDTO ToResult(LibraryDeleter.Deletion deletion, bool deleted, string message) =>
        new(deleted, message, deletion.Names, deletion.BookIds.Count);

    private static string Describe(LibraryDeleter.Deletion deletion)
    {
        var effect = deletion.Type switch
        {
            McpDeleteTypeDTO.Book or McpDeleteTypeDTO.Series => $"This deletes {deletion.BookIds.Count} books and their files for all users.",
            McpDeleteTypeDTO.Shelf => "The shelves are also deleted for the users they are shared with. The series and books are kept.",
            _ => "They are removed from all books, for all users. The books are kept.",
        };
        return $"{effect} This cannot be undone.";
    }

    private InputRequiredException AskUser(LibraryDeleter.Deletion deletion, string tokenId)
    {
        var names = deletion.Names.Take(MaxShownNames).Select(x => $"- {x.Shorten(MaxShownNameLength)}").ToList();
        if (deletion.Names.Count > MaxShownNames)
        {
            names.Add($"... and {deletion.Names.Count - MaxShownNames} more");
        }

        var request = new ElicitRequestParams
        {
            Message = $"Delete from KapitelShelf ({deletion.Type}, {deletion.Names.Count})?\n{string.Join('\n', names)}\n\n{Describe(deletion)}",
            RequestedSchema = new ElicitRequestParams.RequestSchema
            {
                Properties = new Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>
                {
                    [ConfirmProperty] = new ElicitRequestParams.BooleanSchema { Title = "Delete permanently", Default = false },
                },
                Required = [ConfirmProperty],
            },
        };
        return new InputRequiredException(
            new Dictionary<string, InputRequest> { [ConfirmationInput] = InputRequest.ForElicitation(request) },
            this.deleter.RequestConfirmation(deletion, tokenId, inDialog: true));
    }
}
