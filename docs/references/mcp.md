# Connect an AI Assistant (MCP)

Connect an AI assistant such as Claude Code or Codex to KapitelShelf, then search and explore your books by asking questions. For example:

- "Which fantasy books do I have?"
- "List the books of the Middle-earth series in order."
- "What is on my shelf 'Read next'?"
- "What should I read next, based on my ratings?"
- "Are there new volumes of the series I watch?"
- "Which of my books have no category or no tags?"

KapitelShelf uses the [Model Context Protocol (MCP)](https://modelcontextprotocol.io/) for this. Assistants can only read data. They cannot change anything or read the contents of your books.

> ⚠️ The assistant sends the library data it reads to its AI provider, for example Anthropic or OpenAI. This includes titles, descriptions, shelves, and the ratings, notes, reading history and watchlist of your profile.

## 1. Turn On the MCP Server

The MCP server is off by default. An [administrator](./accounts.md#roles) has to turn it on once:

1. Open **Settings** > **Advanced** > **MCP**.
2. Under **MCP Server**, turn on **Enable MCP server**.

When you turn it off again, assistants can no longer connect or use any tools. The access tokens are kept.

## 2. Create an Access Token

Every user creates their own access tokens:

1. Select the [profile](./user-profiles.md) that the assistant should use.
2. Open **Settings** > **Advanced** > **MCP**.
3. In the **Access tokens** section, click **Create token**.
4. Enter a name and select the access: **Read-only** or **Read and write**. Both currently do the same, because there are no tools that change data yet.
5. Click **Create**, then copy the **Access token** and the **Server address**.

The token always belongs to the profile that is active when you create it. The assistant uses the library, shelves, ratings and notes of this profile. To use another profile, switch to it and create another token.

> ⚠️ The token is only shown once. Keep it secret, because everyone who has it can read your library.

The server address is the address of your KapitelShelf API with `/mcp` at the end, for example `https://kapitelshelf.example.com/api/mcp`. Use [HTTPS](../https.md) if you connect over the internet, otherwise others can read your token.

## 3. Connect Your Assistant

Replace the address and `YOUR_TOKEN` with your own.

### Claude Code

```bash
claude mcp add --scope user --transport http kapitelshelf https://kapitelshelf.example.com/api/mcp --header "Authorization: Bearer YOUR_TOKEN"
```

Run `claude mcp list` to check the connection.

### Codex

Codex reads the token from an environment variable:

```bash
codex mcp add kapitelshelf --url https://kapitelshelf.example.com/api/mcp --bearer-token-env-var KAPITELSHELF_TOKEN
```

Set the environment variable `KAPITELSHELF_TOKEN` to your token before you start Codex. Then enter `/mcp` in Codex to check the connection.

### Other Assistants

Any assistant works if it supports MCP over **Streamable HTTP** and can send this header:

```text
Authorization: Bearer YOUR_TOKEN
```

> ℹ️ Assistants that only support logging in with OAuth cannot connect yet.

## What the Assistant Can Do

| Tool                       | Description                                                                                                                                                                                         |
| -------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `search_books`             | Search, filter and sort books, for example by author, category, tag, rating or release date. Can also find books without a category, tag, author, description, cover, release date, or page number. |
| `get_book`                 | Get the full description of a book, its location, your own notes, and a link to it.                                                                                                                 |
| `search_series`            | Search or list series.                                                                                                                                                                              |
| `list_series_books`        | List the books in a series.                                                                                                                                                                         |
| `search_authors`           | Search or list authors.                                                                                                                                                                             |
| `search_categories`        | Search or list categories.                                                                                                                                                                          |
| `search_tags`              | Search or list tags.                                                                                                                                                                                |
| `list_shelves`             | List your own shelves and the ones shared with you, or only those with a certain series.                                                                                                            |
| `list_shelf_series`        | List the series on a shelf.                                                                                                                                                                         |
| `list_recently_read_books` | List the books you last opened in the [book reader](./book-reader.md).                                                                                                                              |
| `list_watchlist`           | List the series on your [watchlist](./watchlist.md) and their new volumes.                                                                                                                   |

Searches only include the [library](./library-and-search.md#your-library) of the profile of the token. [Shelves](./shelves.md) always include all their series. Ask for "all books in KapitelShelf" to include the others. Long lists are split into pages with up to 50 entries.

## Revoke an Access Token

Open **Settings** > **Advanced** > **MCP**. The **Access tokens** section shows the tokens you created for the current profile. To see the tokens of another profile, switch to it. Click the trash icon next to the token and confirm. It stops working immediately.

A token also stops working when:

- your account is disabled, deleted, or loses its role
- its profile is deleted

Changing your password does not revoke your tokens.

## Troubleshooting

| Problem                       | What to do                                                                                                                                          |
| ----------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| Error 401                     | The token is missing, wrong, or revoked, or your account is disabled. Create a new token and connect the assistant again.                           |
| Error 403                     | The MCP server is turned off. Ask an administrator to [turn it on](#1-turn-on-the-mcp-server).                                                      |
| Error 429                     | The assistant sent more than 300 requests in a minute. Wait a minute and try again.                                                                 |
| Error 404, or no connection   | Check that the address points to the API and ends with `/mcp`. With a [reverse proxy](../https.md), it usually contains `/api`.                     |
| The assistant misses books    | They are not in the library of the profile. Ask it to include all books.                                                                            |
