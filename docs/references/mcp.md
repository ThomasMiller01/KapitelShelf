# Connect an AI Assistant (MCP)

Connect an AI assistant such as Claude Code or Codex to KapitelShelf, then search and organize your books by asking. For example:

- "Which fantasy books do I have?"
- "List the books of the Middle-earth series in order."
- "What is on my shelf 'Read next'?"
- "What should I read next, based on my ratings?"
- "Are there new volumes of the series I watch?"
- "Which of my books have no category? Suggest some and apply them."
- "Find all LitRPG books, tag them and put them on a shelf."
- "Merge duplicate authors."

KapitelShelf uses the [Model Context Protocol (MCP)](https://modelcontextprotocol.io/) for this. You decide whether an assistant can only read your library or also [organize it](#organize-your-library). Assistants can only [delete](#delete-books-and-other-data) something if an administrator allows it. They can never import books or read their contents.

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
4. Enter a name and select the access: **Read-only** to search, or **Read and write** to also [organize your library](#organize-your-library).
5. Click **Create**, then copy the **Access token** and the **Server address**.

The token always belongs to the profile that is active when you create it. The assistant uses the library, shelves, ratings and notes of this profile. To use another profile, switch to it and create another token.

> ⚠️ The token is only shown once. Keep it secret, because everyone who has it can read your library, and also change it with **Read and write**.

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

With every token, the assistant can search:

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
| `list_watchlist`           | List the series on your [watchlist](./watchlist.md) and their new volumes.                                                                                                                          |
| `find_duplicates`          | Find series, authors, categories or tags with nearly the same name, such as "Lit RPG" and "lit-rpg".                                                                                                |

With a **Read and write** token, it can also make changes:

| Tool                | Description                                                                                                                      |
| ------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| `edit_books`        | Edit the title, description, series, volume, authors, categories, tags, release date and page number of up to 100 books at once. |
| `rename_item`       | Rename a series, author, category or tag.                                                                                        |
| `merge_items`       | Merge duplicate series, authors, categories or tags.                                                                             |
| `create_shelf`      | Create a shelf.                                                                                                                  |
| `edit_shelf`        | Change the name or description of your own shelf.                                                                                |
| `edit_shelf_series` | Add up to 100 series to a shelf at once, or remove them from it.                                                                 |

Searches only include the [library](./library-and-search.md#your-library) of the profile of the token. [Shelves](./shelves.md) always include all their series. Ask for "all books in KapitelShelf" to include the others. Long lists are split into pages with up to 100 entries.

## Organize Your Library

Let the assistant clean up and categorize many books, instead of editing each one by hand.

> ⚠️ There is no undo. [Create a backup](../migrations.md#create-a-backup) before you reorganize many books.

1. [Create an access token](#2-create-an-access-token) with **Read and write** access and connect your assistant with it.
2. Tell the assistant what to do, and ask for a preview first. It then shows what would change, without saving it.
3. Check the preview, then tell the assistant to apply it.

Example prompts:

- "Which of my books have no category? Suggest some, using my existing categories if possible. Show me the list before you apply it."
- "Find all LitRPG books and add the tag 'LitRPG'. Keep the other tags."
- "Create a shelf 'LitRPG' and add all series with this tag."
- "Find duplicate authors and show me which ones you would merge."
- "Merge 'Sci-Fi' and 'SciFi' into 'Science Fiction'."
- "Move the books 'Dune' and 'Dune Messiah' to the series 'Dune' and set their volumes."

Good to know:

- Changes to books, series, authors, categories and tags apply to **all profiles**, like changes on the website. Shelves only change for their owner and members.
- Only the fields you ask for change. If some books fail, the assistant learns which ones and why, and the others are still saved.
- Series, authors, categories and tags without books are removed automatically. If you move all books out of a series, it also disappears from shelves and watchlists. To combine two series, ask to **merge** them, then the remaining series takes the place of the other on your shelves. Watchlists are not updated.
- The assistant can replace a release date or page number, but not clear it. It cannot change covers, files, ratings or notes.
- It can only add books to a shelf as [whole series](./shelves.md#add-a-series-to-shelves), and cannot reorder or share shelves.
- With thousands of books, the assistant works in steps of 100 books. Start with one category or author to see if you like the result.

## Delete Books and Other Data

By default, assistants cannot delete anything. An [administrator](./accounts.md#roles) can allow it for the whole server:

1. Open **Settings** > **Advanced** > **MCP**.
2. Under **MCP Server**, turn on **Allow deleting**.
3. Read the warning and confirm with **Allow deleting**.

Every assistant with a **Read and write** token can then use the tool `delete_items` to delete up to 100 items at once:

| You delete                | What happens to the books                                      |
| ------------------------- | -------------------------------------------------------------- |
| Books                     | They are deleted together with their files.                    |
| Series                    | All books of the series are deleted together with their files. |
| Authors, categories, tags | The books are kept, but lose the author, category or tag.      |
| Shelves (only your own)   | The series and books are kept.                                 |

Before anything is deleted, you have to confirm it:

- If your assistant supports questions from MCP servers, it shows you what will be deleted. KapitelShelf only deletes it after you confirm.
- Other assistants first get a list of what would be deleted and have to ask you in the chat. KapitelShelf cannot check whether they really did.

> ⚠️ Deleted books and files cannot be restored, and are deleted for **all profiles**. [Create a backup](../migrations.md#create-a-backup) first, do not let your assistant run `delete_items` without asking for permission, and turn the setting off again when you are done.

## Revoke an Access Token

Open **Settings** > **Advanced** > **MCP**. The **Access tokens** section shows the tokens you created for the current profile. To see the tokens of another profile, switch to it. Click the trash icon next to the token and confirm. It stops working immediately.

A token also stops working when:

- your account is disabled, deleted, or loses its role
- its profile is deleted

Changing your password does not revoke your tokens.

## Troubleshooting

| Problem                              | What to do                                                                                                                      |
| ------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------- |
| Error 401                            | The token is missing, wrong, or revoked, or your account is disabled. Create a new token and connect the assistant again.       |
| Error 403                            | The MCP server is turned off. Ask an administrator to [turn it on](#1-turn-on-the-mcp-server).                                  |
| Error 429                            | The assistant sent more than 300 requests in a minute. Wait a minute and try again.                                             |
| Error 404, or no connection          | Check that the address points to the API and ends with `/mcp`. With a [reverse proxy](../https.md), it usually contains `/api`. |
| The assistant cannot change anything | The token is read-only. Create a new token with **Read and write** access and connect the assistant again.                      |
| The assistant cannot delete anything | Deleting is turned off. Ask an administrator to [allow it](#delete-books-and-other-data).                                       |
| The assistant misses books           | They are not in the library of the profile. Ask it to include all books.                                                        |
