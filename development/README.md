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

➡️ See [SetupForMobile.md](./SetupForMobile.md) for full setup and build instructions.

## Reader translation

The book reader translates selected text using LibreTranslate.

The development stack includes English, German, and Russian. To add languages, edit `LT_LOAD_ONLY` in [docker-compose.yaml](./docker-compose.yaml), then run `npm run dev:run:docker-compose` again.

## Swagger

Generate swagger json

```bash
dotnet tool install --global Swashbuckle.AspNetCore.Cli --version 8.1.2
```

## .NET EFCore Migrations

```bash
dotnet tool install --global dotnet-ef --version 9.0.5
```
