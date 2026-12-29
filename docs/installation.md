# Installation Guide

This guide shows you how to install KapitelShelf for the first time.

KapitelShelf consists of three parts: the **website** you open in your browser (called _frontend_), the **API** that manages your books and logins, and a **PostgreSQL database**.

## Choose an Installation Method

| Method                                    | Choose it if                                                                    |
| ----------------------------------------- | ------------------------------------------------------------------------------- |
| [Docker Compose](#docker-compose)         | You have a home server, NAS, or PC with Docker. The easiest way for most users. |
| [Helm](#helm)                             | You already run a Kubernetes cluster.                                           |
| [Docker (Standalone)](#docker-standalone) | You want to manage each container and the database yourself.                    |

After the installation:

1. [Create the first administrator account](./quickstart.md#2-create-the-first-administrator-account).
2. [Set up HTTPS](./https.md) if you open KapitelShelf over the internet or want to use the Android app.
3. _Optional:_ [Install the Android app](#android-app), [connect an external login](./external-login.md), or [enable translations](#enable-translations-and-dictionary-lookup). See all [Optional Features](./optional-features.md).

> ℹ️ Do you already use KapitelShelf? Follow the [Upgrade and Migration Guide](./migrations.md) instead.

## Docker Compose

1. Download the example [docker-compose.yaml](../examples/docker-compose/docker-compose.yaml) into a new folder.
2. Open the file and replace the database password `kapitelshelf` with your own. It is used twice: as `KapitelShelf__Database__Password` and as `POSTGRES_PASSWORD`. Both must be the same.
3. Do you want to open KapitelShelf from other devices? Replace `localhost` in the three [addresses](#set-your-addresses).
4. Start KapitelShelf from that folder:

   ```bash
   docker compose up -d
   ```

5. Open `http://localhost:5173`, or the address you configured. The first start can take a minute.

Now [create the first administrator account](./quickstart.md#2-create-the-first-administrator-account).

> ⚠️ Set the database password before the first start. Changing `POSTGRES_PASSWORD` later has no effect on an existing database.

## Helm

See the [Helm Chart README](../helm/kapitelshelf/README.md#installing-the-chart) for the installation and all configuration options.

## Docker (Standalone)

You need a running PostgreSQL server with an empty database named `kapitelshelf`.

1. Start the API. Replace the database host, username, and password with yours:

   ```bash
   docker run -d \
       --name=kapitelshelf-api \
       -p 5261:5261 \
       -e KapitelShelf__Database__Host=192.168.0.10:5432 \
       -e KapitelShelf__Database__Username=kapitelshelf \
       -e KapitelShelf__Database__Password=your-database-password \
       -e KapitelShelf__Domain=http://localhost:5261 \
       -e KapitelShelf__FrontendDomain=http://localhost:5173 \
       -v ./data:/var/lib/kapitelshelf/data \
       --restart unless-stopped \
       thomasmiller01/kapitelshelf-api
   ```

2. Start the website:

   ```bash
   docker run -d \
       --name=kapitelshelf-frontend \
       -p 5173:5173 \
       -e VITE_KAPITELSHELF_API=http://localhost:5261 \
       --restart unless-stopped \
       thomasmiller01/kapitelshelf-frontend
   ```

3. Open `http://localhost:5173` and [create the first administrator account](./quickstart.md#2-create-the-first-administrator-account).

> ⚠️ Keep the `data` folder. It contains your book files, and the keys that keep your users logged in.

### Images

The images are available on Docker Hub ([frontend](https://hub.docker.com/r/thomasmiller01/kapitelshelf-frontend), [API](https://hub.docker.com/r/thomasmiller01/kapitelshelf-api)) and GitHub ([frontend](https://github.com/thomasmiller01/KapitelShelf/pkgs/container/kapitelshelf-frontend), [API](https://github.com/thomasmiller01/KapitelShelf/pkgs/container/kapitelshelf-api)).

To stay on a fixed version, add the same version tag to both images. You find all versions under [Releases](https://github.com/ThomasMiller01/KapitelShelf/releases).

## Configuration

These settings are for Docker Compose and standalone Docker. With Helm, the chart sets them for you.

### Set Your Addresses

KapitelShelf must know the addresses you type into your browser. Otherwise, it cannot load data or log you in.

| Setting                        | Container | What to enter                | Example                    |
| ------------------------------ | --------- | ---------------------------- | -------------------------- |
| `VITE_KAPITELSHELF_API`        | Frontend  | The address of the API.      | `http://192.168.0.10:5261` |
| `KapitelShelf__Domain`         | API       | The same address of the API. | `http://192.168.0.10:5261` |
| `KapitelShelf__FrontendDomain` | API       | The address of the website.  | `http://192.168.0.10:5173` |

- Enter the addresses exactly as in your browser, including `http://` or `https://` and the port, and without a `/` at the end.
- `localhost` only works on the computer that runs KapitelShelf.
- Use the same domain and either `http` or `https` for both, for example `https://books.example.com` and `https://api.example.com`. Browsers do not send the login between unrelated domains.

After a change, run `docker compose up -d` again. With standalone Docker, remove the container and create it again with the new settings.

### All Settings

**Frontend container**

| Setting                 | Default                 | Description             |
| ----------------------- | ----------------------- | ----------------------- |
| `VITE_KAPITELSHELF_API` | `http://localhost:5261` | The address of the API. |

**API container**

| Setting                                | Default                      | Description                                                                                                                                                 |
| -------------------------------------- | ---------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `KapitelShelf__Domain`                 | `http://localhost:5261`      | The address of the API.                                                                                                                                     |
| `KapitelShelf__FrontendDomain`         | `http://localhost:5173`      | The address of the website. The default only applies while the API runs on `localhost`.                                                                     |
| `KapitelShelf__SetupCode`              | Generated for you            | Your own code for [creating the first administrator](./quickstart.md#2-create-the-first-administrator-account), with 32 to 256 characters. Keep it private. |
| `KapitelShelf__OpenIdConnectProviders` | None                         | Log in with Keycloak, Authentik, and others. See [External Login](./external-login.md).                                                                     |
| `KapitelShelf__Database__Host`         | `host.docker.internal`       | The address of the database, with an optional port, for example `192.168.0.10:5432`.                                                                        |
| `KapitelShelf__Database__Username`     | `kapitelshelf`               | The database user.                                                                                                                                          |
| `KapitelShelf__Database__Password`     | `kapitelshelf`               | The database password.                                                                                                                                      |
| `KapitelShelf__DataDir`                | `/var/lib/kapitelshelf/data` | The folder inside the container for book files and login keys. Always store it in a volume.                                                                 |
| `KapitelShelf__Translation__...`       | None                         | See [Enable Translations and Dictionary Lookup](#enable-translations-and-dictionary-lookup).                                                                |

The rules for passwords, sessions, and locked accounts are fixed. You find them in [Accounts and Login](./references/accounts.md#log-in).

## Android App

> [Why is KapitelShelf only available on Android and not on iOS?](./faq.md#why-is-kapitelshelf-only-available-on-android-and-not-on-ios)

The app connects to your own KapitelShelf, so install that first.

> ⚠️ The app only works with an `https://` address. See [HTTPS and Reverse Proxy](./https.md).

1. On your Android device, open the [latest KapitelShelf release](https://github.com/ThomasMiller01/KapitelShelf/releases/latest).
2. Under **Assets**, download `KapitelShelf-x.y.z.apk`. Use the same version as your KapitelShelf server, which you find under **Settings** > **About**.
3. Open the downloaded file to install it. Android may ask you to allow installing unknown apps.
4. Open the app and enter the address of your **API**, for example `https://kapitelshelf.example.com/api`. Then tap **Continue**.

   <img src="./.attachments/installation/mobile/setup-backend.png" alt="Enter the address of the API" width="300"/>

5. [Log in](./references/accounts.md#log-in-with-the-android-app) with your account.

To connect to a different KapitelShelf later, tap **Change API URL** on the login page. Administrators also find it under **Settings** > **General**.

<img src="./.attachments/installation/mobile/change-backend.png" alt="Change API URL" width="300"/>

## External Login (OpenID Connect)

Let your users log in with Keycloak, Authentik, or another provider. See [External Login](./external-login.md).

## Enable Translations and Dictionary Lookup

Translations use LibreTranslate. Word definitions use a self-hosted WiktApi service with Wiktionary data. The person managing your KapitelShelf server can enable either feature independently.

> ⚠️ Self-hosting these services can use substantial CPU, RAM, and disk space, especially while LibreTranslate downloads models and WiktApi downloads and imports dictionary editions. By default, Helm allocates 10 GiB for translation models and 50 GiB for dictionary data and import files. Enable only the services you need and start with the languages you use.

### Helm

1. In your Helm values file, set `global.deployLibreTranslate: true` for translations, `global.deployWiktApi: true` for dictionary lookup, or both. Both settings default to `false`.
2. The bundled services default to English, German, and Russian. Set `libretranslate.languages` to a comma-separated list of language codes for model downloads. Set `wiktapi.editions` to a comma-separated list of Wiktionary edition codes before the first import.
3. Apply the values when installing or upgrading your Helm release. The chart connects the KapitelShelf API to the bundled services automatically. Allow time for the initial model download and dictionary import.

To use an existing self-hosted WiktApi service, keep `global.deployWiktApi` set to `false` and set `wiktapi.externalBaseUrl` to the service's base URL.

### Docker Compose

1. In the [example Compose file](../examples/docker-compose/docker-compose.yaml), uncomment the `libretranslate` service for translations or both `wiktapi-init` and `wiktapi` for dictionary lookup. You can enable both features.
2. Uncomment the matching URL under `services.api.environment` and the matching volume under `volumes`. The example defaults to English, German, and Russian. Set `LT_LOAD_ONLY` for translation models and `WIKTAPI_EDITIONS` before the first dictionary import.
3. Run `docker compose up -d` from the directory containing the Compose file. Allow time for the translation models to download and for the dictionary import to finish.

### Standalone Docker or Existing Services

1. Run LibreTranslate with the models you need and/or WiktApi with the Wiktionary editions you need. Use persistent storage for downloaded models and imported dictionary data.
2. Set the applicable environment variables on the **KapitelShelf API** container. In Docker Compose, add them under `services.api.environment`. With standalone Docker, pass them with `-e` when creating the API container.

   | Environment variable                           | Value                                                              |
   | ---------------------------------------------- | ------------------------------------------------------------------ |
   | `KapitelShelf__Translation__BaseUrl`           | LibreTranslate base URL, for example `http://libretranslate:5000`. |
   | `KapitelShelf__Translation__ApiKey`            | LibreTranslate API key, if your service requires one.              |
   | `KapitelShelf__Translation__DictionaryBaseUrl` | WiktApi base URL, for example `http://wiktapi:3000`.               |

3. Use URLs reachable from the API container. The example hostnames work when the services share a Docker network with the API container and use those service names. Recreate the API container with the new configuration. If only the API configuration changed in Compose, run `docker compose up -d api`.

### Check Availability

Open **Settings** > **General** in KapitelShelf. The **Translations** and **Dictionary** sections show **Available** and list their languages once the API can retrieve them. If a service still shows **Not Available** after startup, check that its models or editions are ready and that the KapitelShelf API can reach its configured URL. Under **Translations**, use **Preferred Target** to set your preferred translation language.
