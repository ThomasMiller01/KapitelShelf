# Global Settings

Global settings affect the entire KapitelShelf instance rather than a single user. Open them with **Settings** > **General**. Only [administrators](./accounts.md#roles) can open and change them.

![General settings](../.attachments/references/global-settings/general_settings.png)

## Watchlist

| Setting                     | Default | Description                                                                                       |
| --------------------------- | ------- | ------------------------------------------------------------------------------------------------- |
| Automatic watchlist updates | `false` | Check for new volumes throughout the day. See [Watchlist](./watchlist.md#refresh-the-watchlist). |

## Metadata

| Setting              | Default | Description                                                                                            | Note                                 |
| -------------------- | ------- | ------------------------------------------------------------------------------------------------------ | ------------------------------------ |
| Google Books API Key | _empty_ | Required to import metadata from Google. See [Set Up Google Books](./metadata.md#set-up-google-books). | Only administrators can see the key. |

## Cloud Storage

| Setting                | Default | Description                                                                 | Note                                                                              |
| ---------------------- | ------- | --------------------------------------------------------------------------- | --------------------------------------------------------------------------------- |
| Enable `rclone bisync` | `false` | Allows two-way synchronization between KapitelShelf and the cloud provider. | _Experimental_. When disabled, books are only copied from the cloud to KapitelShelf. |

## Translations and Dictionary

These sections show whether the optional reader services are **Available** and which languages they offer. See [Enable Translations and Dictionary Lookup](../installation.md#enable-translations-and-dictionary-lookup).

**Preferred Target** is the language the reader translates into. It is saved for your own profile.

## AI

See the [AI Quickstart](../ai.md) for the setup.

| Setting     | Default               | Description                                                      | Note |
| ----------- | --------------------- | ---------------------------------------------------------------- | ---- |
| AI Provider | `Disable AI features` | Select which AI provider should be used for AI-powered features. |      |

### AI Features

| Feature                    | Description                                                                             |
| -------------------------- | --------------------------------------------------------------------------------------- |
| Import Metadata Generation | Automatically generate metadata using AI (e.g. tags & categories) when importing books. |

### Ollama Provider

| Setting           | Default                             | Description                                               | Note                                                        |
| ----------------- | ----------------------------------- | --------------------------------------------------------- | ----------------------------------------------------------- |
| Ollama Server URL | `http://host.docker.internal:11434` | Specify the URL of the Ollama server.                     | The server must be reachable from the KapitelShelf API. |
| Model             | `gemma2:9b`                         | The AI model used in Ollama for KapitelShelf AI features. |                                                             |

## MCP Server

These settings are under **Settings** > **Advanced** > **MCP**.

| Setting           | Default | Description                                                                                             |
| ----------------- | ------- | ------------------------------------------------------------------------------------------------------- |
| Enable MCP server | `false` | Let users connect AI assistants to their library. See [Connect an AI Assistant](./mcp.md). |
| Allow deleting    | `false` | Let AI assistants delete books, their files, and other data after asking the user. See [Delete Books and Other Data](./mcp.md#delete-books-and-other-data). |
