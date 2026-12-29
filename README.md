# KapitelShelf

KapitelShelf is a modern web app for managing and reading your personal book library.  
It supports both digital books (EPUB, PDF, etc.) and physical collections, with a clean interface for browsing and managing your library.

[![Release](https://img.shields.io/github/v/release/ThomasMiller01/KapitelShelf)](./CHANGELOG.md)
[![License](https://img.shields.io/github/license/thomasmiller01/kapitelshelf)](./LICENSE)

![Home Page](./docs/.attachments/home_page.png)

## Features

- Manage physical and digital books with file support
- Built-in reader with synced reading progress, translations and dictionary lookup
- Browse and search books, series, authors and tags
- Personal and shared shelves to organize your series
- Filtering (tags, categories, series, location) _(planned)_
- Import and sync books from cloud storages (OneDrive)
- Import metadata from Amazon, Google and OpenLibrary
- Watchlist for upcoming volumes of your series
- User Profiles that sync settings across devices
- User accounts and external login (Keycloak, Authentik, etc.)
- AI features like automatic metadata generation
- MCP support to connect AI assistants like Claude Code and Codex to your library
- Available on Web and Android
- OPDS support for eReaders _(planned)_

## Installation

Refer to the [Installation Guide](docs/installation.md) for instructions.

## Quick Start

See the [Quickstart Guide](docs/quickstart.md) for an introduction to using KapitelShelf.

## Documentation

- [Installation Guide](docs/installation.md)
- [Quickstart Guide](docs/quickstart.md)
- [Development Guide](docs/development.md)
- [Upgrade and Migration Guide](docs/migrations.md)
- [Helm Chart](helm/kapitelshelf/README.md)
- [Examples](examples/README.md)
- [References](docs/references.md)
- [Third-party services and software](docs/third-party.md)
- [FAQ](docs/faq.md)

## Development

### Technologies

|          |                                                                                                                                                      |
| -------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| Frontend | [Vite](https://vitejs.dev/) • [React](https://react.dev/) • [MUI](https://mui.com/)                                                                  |
| Backend  | [ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/) • [EF Core](https://learn.microsoft.com/en-us/ef/core/) • [NUnit](https://nunit.org/) |
| Database | [PostgreSQL](https://www.postgresql.org/)                                                                                                            |

### Guide

Refer to the [Development Guide](docs/development.md) for instructions.

Contributions are welcome! Please read the [Contributing Guide](./CONTRIBUTING.md).

## Support

If you like KapitelShelf, consider giving a ⭐ on GitHub!

## License

KapitelShelf is licensed under the MIT License.  
See [LICENSE](./LICENSE) for more information.

## Credits

❤️ Special thanks to [Leonie Tröster](https://leonie-troester.de/) for drawing the wonderful images featured in KapitelShelf.

Thanks to the teams behind rclone, LibreTranslate, WiktApi, and Ollama.
See [Third-party services and software](./docs/third-party.md) for details on what features they made possible.

## Fun Fact

The name **KapitelShelf** combines the German word **"Kapitel"** (meaning _chapter_) and the English word **"Shelf"**.  
It's a simple nod to organizing your collection of books, one chapter at a time.

> "KapitelShelf - Organizing chaos, one chapter at a time."
