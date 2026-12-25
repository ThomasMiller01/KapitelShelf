# Installation Guide

Installation methods:

- [Helm Chart](#helm-chart)
- [docker-compose](#docker-compose)
- [Docker (Standalone)](#docker-standalone)
- [Mobile (Android)](#mobile-android)

Enable additional features:

- [External Login (OpenID Connect)](#external-login-openid-connect)
- [Enable Translations and Dictionary Lookup](#enable-translations-and-dictionary-lookup)

<br />

---

<br />

> ⚠️ KapitelShelf relies on a PostgreSQL database, but the docker images **do not** include a database server - you must configure your own PostgreSQL connection via environment variables.

> ℹ️ If you'd prefer not to install and manage PostgreSQL yourself, either the below helm chart or the docker-compose file will automatically set up and configure a PostgreSQL instance for you.

## Helm Chart

Deploy KapitelShelf to your Kubernetes cluster using a Helm chart. This option installs all core components (frontend, API) and can optionally provision a bundled PostgreSQL database.

For a detailed installation and configuration options see the Helm chart's [README](../helm/kapitelshelf/README.md).

## docker-compose

You can find an example `docker-compose.yaml` file in [examples/docker-compose](../examples/docker-compose/docker-compose.yaml).

To choose the initial administrator setup code yourself, add `KapitelShelf__SetupCode` under `services.api.environment` before starting the containers. Set it to a private, randomly generated value of 32 to 256 characters with no leading or trailing whitespace. Keep the value private and use it during [administrator setup](./quickstart.md#2-create-the-first-administrator-account). If you omit it, the API generates a code in its data volume.

## Docker (Standalone)

If you prefer to manage each container yourself.

### Registry

The docker images are published on:

|          | Image                                  | Registries                                                                                                                                                                  |
| -------- | -------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Frontend | `thomasmiller01/kapitelshelf-frontend` | [DockerHub](https://hub.docker.com/r/thomasmiller01/kapitelshelf-frontend) • [ghcr.io](https://github.com/thomasmiller01/KapitelShelf/pkgs/container/kapitelshelf-frontend) |
| API      | `thomasmiller01/kapitelshelf-api`      | [DockerHub](https://hub.docker.com/r/thomasmiller01/kapitelshelf-api) • [ghcr.io](https://github.com/thomasmiller01/KapitelShelf/pkgs/container/kapitelshelf-api)           |

Starting with KapitelShelf **0.4.0**, the frontend, API, Android app, and Helm chart share one release version. Use the same exact version tag for both images when pinning a deployment. Every release includes all components, even when only one changed. Release notes and downloads are available in [KapitelShelf Releases](https://github.com/ThomasMiller01/KapitelShelf/releases/latest).

### Frontend

```bash
docker run -d \
    --name=kapitelshelf-frontend \
    -p 5173:5173 \
    -e VITE_KAPITELSHELF_API=http://localhost:5261 \
    --restart unless-stopped \
    thomasmiller01/kapitelshelf-frontend
```

#### Environment Variables

| Environment Variable    | Default                 |
| ----------------------- | ----------------------- |
| `VITE_KAPITELSHELF_API` | `http://localhost:5261` |

### API

```bash
docker run -d \
    --name=kapitelshelf-api \
    -p 5261:5261 \
    -e KapitelShelf__DataDir=/var/lib/kapitelshelf/data \
    -e KapitelShelf__Database__Host=host.docker.internal:5432 \
    -e KapitelShelf__Database__Username=kapitelshelf \
    -e KapitelShelf__Database__Password=kapitelshelf \
    -e KapitelShelf__Domain=http://localhost:5261 \
    -v ./data:/var/lib/kapitelshelf/data \
    --restart unless-stopped \
    thomasmiller01/kapitelshelf-api
```

#### Environment Variables

| Environment Variable               | Default                         | Settings Path (appsettings.json) |
| ---------------------------------- | ------------------------------- | -------------------------------- |
| `KapitelShelf__SetupCode`          | Generated in the data directory | `KapitelShelf.SetupCode`         |
| `KapitelShelf__DataDir`            | `/var/lib/kapitelshelf/data`    | `KapitelShelf.DataDir`           |
| `KapitelShelf__Database__Host`     | `host.docker.internal:5432`     | `KapitelShelf.Database.Host`     |
| `KapitelShelf__Database__Username` | `kapitelshelf`                  | `KapitelShelf.Database.Username` |
| `KapitelShelf__Database__Password` | `kapitelshelf`                  | `KapitelShelf.Database.Password` |
| `KapitelShelf__Domain`             | `http://localhost:5261`         | `KapitelShelf.Domain`            |
| `KapitelShelf__FrontendDomain`     | `http://localhost:5173`         | `KapitelShelf.FrontendDomain`    |

#### Frontend Address

For the login to work, the API must know the addresses you use in your browser. With Helm or on `http://localhost:5173`, there is nothing to do. Otherwise, set both on the API container:

- `KapitelShelf__Domain`: the address of the API, for example `http://192.168.0.10:5261`
- `KapitelShelf__FrontendDomain`: the address of KapitelShelf itself, for example `http://192.168.0.10:5173`

> ⚠️ KapitelShelf cannot load data if you open it with an address that is not configured here. A different port also counts as a different address. Use the same domain for both, for example `https://books.example.com` and `https://api.example.com`, because browsers do not send the login between unrelated domains.

To choose your own initial administrator setup code, set `KapitelShelf__SetupCode` on the API container to a private, randomly generated value of 32 to 256 characters with no leading or trailing whitespace. For example, add `-e 'KapitelShelf__SetupCode=your-private-code'` to the API command above and replace the placeholder with your code. Keep the value private and use it during [administrator setup](./quickstart.md#2-create-the-first-administrator-account). If you omit it, the API generates a code in its data directory.

## Mobile (Android)

> [Why is KapitelShelf only available on Android and not on iOS?](./faq.md#why-is-kapitelshelf-only-available-on-android-and-not-on-ios)

> ⚠️ The mobile app does not support [logging in](./references/accounts.md) yet, which the KapitelShelf API now requires. Until it does, open the web app in the browser of your device.

> ⚠️ To use the mobile app, you must first have a KapitelShelf backend up and running.

The easiest way to do this is by using either:

- [Helm Chart](#helm-chart) - recommended for Kubernetes setups
- [docker-compose](#docker-compose) - simple and local, but make sure your backend is reachable over the network from your mobile device

Once your backend is running:

1. Visit the [KapitelShelf Releases](https://github.com/ThomasMiller01/KapitelShelf/releases/latest).
2. Locate the latest **KapitelShelf vx.y.z** release. Older releases use component-specific names such as `frontend@x.y.z`.
3. Under **Assets**, download the APK file named `KapitelShelf-x.y.z.apk` _(with `x.y.z` being the version of the release)_.
4. Install this APK on your Android device. You may need to enable "Install unknown apps" in your Android settings.

Once installed, open the app. You'll be prompted to configure the URL of your KapitelShelf backend:

<img src="./.attachments/installation/mobile/setup-backend.jpg" alt="Setup backend" width="300"/>

You can change this later by opening **Settings** > **General** in the left sidebar and clicking the **Change API URL** button:

<img src="./.attachments/installation/mobile/change-backend.jpg" alt="Change API URL" width="300"/>

## External Login (OpenID Connect)

Let your users log in with an account they already have, for example through Keycloak. You can add as many login providers as you like. Local accounts keep working alongside them.

The steps below use Keycloak. Replace `https://kapitelshelf.example.com/api` with the address of your KapitelShelf API.

> ⚠️ With Docker, set `KapitelShelf__Domain` to the exact address you use to open the KapitelShelf API in your browser. With Helm, this is set for you.

> ℹ️ Do you use Docker with different addresses for KapitelShelf and its API? Then also set the [frontend address](#frontend-address).

### 1. Prepare Keycloak (or other provider)

1. Open your realm and create a new **OpenID Connect** client named `kapitelshelf`.
2. Turn on **Client authentication** and leave **Standard flow** enabled.
3. Under **Valid redirect URIs**, enter the address of your KapitelShelf API followed by `/signin-oidc/` and the provider name:

   ```text
   https://kapitelshelf.example.com/api/signin-oidc/keycloak
   ```

4. Under **Valid post logout redirect URIs**, enter the same address with `/signout-callback-oidc/` instead. Without it, Keycloak shows an error when your users log out.

   ```text
   https://kapitelshelf.example.com/api/signout-callback-oidc/keycloak
   ```

5. Save the client and copy the **Client secret** from the **Credentials** tab.

### 2. Add the Provider to KapitelShelf

You need the following details:

| Setting       | What to enter                                                                                                     |
| ------------- | ----------------------------------------------------------------------------------------------------------------- |
| Name          | A short, unique name, for example `keycloak`. Use only lowercase letters, numbers, and hyphens.                   |
| Display name  | The name your users see, for example `Keycloak`.                                                                  |
| Authority     | The address of your Keycloak realm, for example `https://keycloak.example.com/realms/myrealm`. HTTPS is required. |
| Client ID     | The name of the client you created, for example `kapitelshelf`.                                                   |
| Client secret | The secret you copied from Keycloak.                                                                              |

> ⚠️ Choose the name carefully and do not change it later. Otherwise, users of this provider can no longer access their accounts.

**Helm**

Add the provider to your values file and upgrade your release. For more providers, add more entries to the list.

```yaml
global:
  openIdConnectProviders:
    - name: keycloak
      displayName: Keycloak
      authority: https://keycloak.example.com/realms/myrealm
      clientId: kapitelshelf
      clientSecret: your-client-secret
```

**Docker Compose**

Add the provider under `services.api.environment` and run `docker compose up -d`. For more providers, repeat the lines with `1`, `2`, and so on instead of `0`.

```yaml
KapitelShelf__OpenIdConnectProviders__0__Name: keycloak
KapitelShelf__OpenIdConnectProviders__0__DisplayName: Keycloak
KapitelShelf__OpenIdConnectProviders__0__Authority: https://keycloak.example.com/realms/myrealm
KapitelShelf__OpenIdConnectProviders__0__ClientId: kapitelshelf
KapitelShelf__OpenIdConnectProviders__0__ClientSecret: your-client-secret
```

**Docker (Standalone)**

Pass the same settings with `-e` when you create the API container, for example `-e KapitelShelf__OpenIdConnectProviders__0__Name=keycloak`.

### 3. Log In and Approve Users

New users need your approval before they can use KapitelShelf. See [Accounts and Login](./references/accounts.md) for how to log in and approve them.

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
