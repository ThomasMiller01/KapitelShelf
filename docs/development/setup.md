# Setup Development Environment

VSCode Tasks:

- **Dev: Run All** -> start development environment locally

## Requirements

- docker

Strongly suggest:

- use VSCode for frontend / building
- use VS for backend

- helm
- [helm-docs](https://github.com/norwoodj/helm-docs)

### Mobile development requirements

If you want to build and run the mobile app locally, you also need:

- Java JDK 17 (required for Android/Gradle)
- Android Studio (includes SDK, emulator, platform tools)
- CocoaPods (for iOS, only on macOS)

➡️ See [Mobile Development](./mobile.md) for full setup and build instructions.

## Reader translation and dictionary

The book reader translates selected text using LibreTranslate.

The development stack includes English, German, and Russian. To add languages, edit `LT_LOAD_ONLY` in [docker-compose.yaml](../../development/docker-compose.yaml), then run `npm run dev:run:docker-compose` again.

The reader uses local WiktApi for word definitions. On first startup, `wiktapi-init` downloads and imports the English, German, and Russian Wiktionary editions before WiktApi starts. This takes time and several gigabytes of disk space. The database is kept in the `wiktapi_data` volume for subsequent starts.

## Swagger

Generate swagger json

```bash
dotnet tool install --global Swashbuckle.AspNetCore.Cli --version 11.0.1
```

## .NET EFCore Migrations

```bash
dotnet tool install --global dotnet-ef --version 11.0.1
```
