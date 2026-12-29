# Optional Features

Some features of KapitelShelf are turned off by default or need to be set up before you can use them. This page lists them and shows you where to continue.

You can set up each feature at any time, and only the ones you need.

## Set Up on Your Server during KapitelShelf installation

For these, you change your installation or run an additional service. This is done by the person who manages your KapitelShelf server.

| Feature        | What it adds                                                                                   | Set it up                                                                               | Use it                                                                         |
| -------------- | ---------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------ |
| Translations   | Translate text in the book reader. Needs LibreTranslate.                                       | [Enable Translations](./installation.md#enable-translations-and-dictionary-lookup)      | [Translate Text](./references/book-reader.md#translate-text-or-look-up-a-word) |
| Dictionary     | Look up word definitions in the book reader. Needs WiktApi.                                    | [Enable Dictionary Lookup](./installation.md#enable-translations-and-dictionary-lookup) | [Look Up a Word](./references/book-reader.md#translate-text-or-look-up-a-word) |
| AI features    | Generate metadata, such as tags and categories, when you import books. Needs an Ollama server. | [AI Quickstart](./ai.md)                                                                | [AI Features](./references/global-settings.md#ai-features)                     |
| External login | Log in with Keycloak, Authentik, or another OpenID Connect provider.                           | [External Login](./external-login.md)                                                   | [Use an External Provider](./references/accounts.md#use-an-external-provider)  |
| HTTPS          | An encrypted connection. Required over the internet and for the Android app.                   | [HTTPS and Reverse Proxy](./https.md)                                                   |                                                                                |
| Android app    | Use KapitelShelf on your Android device. Needs HTTPS.                                          | [Install the Android App](./installation.md#android-app)                                | [Log In with the App](./references/accounts.md#log-in-with-the-android-app)    |

## Set Up in KapitelShelf (frontend)

You only need the KapitelShelf website for these. Global settings can only be changed by an [administrator](./references/accounts.md#roles).

| Feature                     | What it adds                                                                                                       | Set it up                                                                                  | Use it                                                                   |
| --------------------------- | ------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------ |
| Google Books metadata       | Google as an additional source when you import metadata. Needs your own free API key.                              | [Set Up Google Books](./references/metadata.md#set-up-google-books)                        | [Import Metadata](./references/metadata.md#import-metadata-for-a-book)   |
| Cloud storage               | Import and sync books from OneDrive. Needs your own free Microsoft application.                                    | [Configure a Cloud Provider](./references/cloud-storage.md#configure-a-new-cloud-provider) | [Cloud Storage](./references/cloud-storage.md)                           |
| Two-way cloud sync          | Also copy changes from KapitelShelf to your cloud storage. _Experimental_.                                         | [Global Settings](./references/global-settings.md#cloud-storage)                           | [Bi-directional Sync](./references/cloud-storage.md#bi-directional-sync) |
| Automatic watchlist updates | Check for new volumes throughout the day. Without it, you can still trigger the update for the watchlist yourself. | [Global Settings](./references/global-settings.md#watchlist)                               | [Watchlist](./references/watchlist.md#refresh-the-watchlist)             |
| AI assistants (MCP)         | Search and organize your library with AI assistants such as Claude Code or Codex.                                  | [Turn On the MCP Server](./references/mcp.md#1-turn-on-the-mcp-server)                     | [AI Assistants](./references/mcp.md)                                     |
