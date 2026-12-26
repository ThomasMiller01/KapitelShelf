# External Login

Let your users log in to KapitelShelf with an account they already have. This works with every provider that supports **OpenID Connect**, such as Keycloak or Authentik.

You can add as many providers as you like. Accounts with a KapitelShelf password keep working.

## Before You Start

- [Create the first administrator account](./quickstart.md#2-create-the-first-administrator-account). External logins only work afterwards.
- Your provider must be reachable over `https://`, both from your browser and from the KapitelShelf server, with a certificate the server trusts.
- KapitelShelf must know [its own addresses](./installation.md#set-your-addresses). With Helm, this is done for you.

### Choose a Name

Choose a short name for your provider, for example `keycloak`. Use only lowercase letters, numbers, and hyphens.

> ⚠️ Do not change the name later. Otherwise, the users of this provider lose access to their accounts.

### Redirect Addresses

Your provider needs two addresses, so it can send your users back to KapitelShelf. Both start with the address of your **API**:

| Purpose      | Address                                              |
| ------------ | ---------------------------------------------------- |
| After login  | `<API address>/signin-oidc/<provider name>`           |
| After logout | `<API address>/signout-callback-oidc/<provider name>` |

The examples use the API address `https://kapitelshelf.example.com/api`. Replace it with yours, for example `http://localhost:5261`.

## 1. Set Up Your Provider

Follow the steps for your provider: [Keycloak](#keycloak), [Authentik](#authentik), or [another one](#other-providers).

### Keycloak

1. Open your realm, go to **Clients**, and click **Create client**.
2. Select **OpenID Connect** and enter `kapitelshelf` as **Client ID**.
3. Turn on **Client authentication** and leave **Standard flow** enabled.
4. Enter this under **Valid redirect URIs**:

   ```text
   https://kapitelshelf.example.com/api/signin-oidc/keycloak
   ```

5. Enter this under **Valid post logout redirect URIs**:

   ```text
   https://kapitelshelf.example.com/api/signout-callback-oidc/keycloak
   ```

6. Save the client. Open the **Credentials** tab and copy the **Client Secret**.

Your settings for the next step:

| Setting       | Value                                                                                      |
| ------------- | ------------------------------------------------------------------------------------------ |
| Name          | `keycloak`                                                                                 |
| Display name  | `Keycloak`                                                                                 |
| Authority     | `https://keycloak.example.com/realms/myrealm`, with your own domain and realm               |
| Client ID     | `kapitelshelf`                                                                             |
| Client secret | The secret you copied                                                                      |

### Authentik

1. Open the **Admin interface**, go to **Applications** > **Applications**, and click **New Application**.
2. Enter `KapitelShelf` as name and `kapitelshelf` as **slug**, then click **Next**.
3. Select **OAuth2/OIDC** as provider type and click **Next**.
4. Keep the client type **Confidential**. Copy the **Client ID** and the **Client Secret**.
5. Under **Redirect URIs**, add an entry with **Strict** and **Authorization**:

   ```text
   https://kapitelshelf.example.com/api/signin-oidc/authentik
   ```

6. Add a second entry with **Strict** and **Post Logout**:

   ```text
   https://kapitelshelf.example.com/api/signout-callback-oidc/authentik
   ```

7. Select a **Signing Key**, for example the default `authentik Self-signed Certificate`. Leave the **Encryption Key** empty.
8. Finish creating the application.

> ℹ️ Buttons and labels can differ between Authentik versions. If yours has no **Post Logout** option, skip step 6. After logging out, your users may then stay on the Authentik page.

Your settings for the next step:

| Setting       | Value                                                                                                       |
| ------------- | ----------------------------------------------------------------------------------------------------------- |
| Name          | `authentik`                                                                                                 |
| Display name  | `Authentik`                                                                                                 |
| Authority     | `https://authentik.example.com/application/o/kapitelshelf/`, with your own domain and slug, and the `/` at the end |
| Client ID     | The client ID you copied                                                                                    |
| Client secret | The secret you copied                                                                                       |

### Other Providers

Create an application for a website, often called **web application** or **confidential client**. Then:

- Enter both [redirect addresses](#redirect-addresses).
- Allow the login method **authorization code**.
- Allow the scopes `openid`, `profile`, and `email`. KapitelShelf uses the username of the provider, or the email address if there is none.
- Copy the client ID and the client secret.

The **authority** is the address of your provider. It is correct if you see a page of text when you add `/.well-known/openid-configuration` to it and open it in your browser.

## 2. Add the Provider to KapitelShelf

Use the settings from step 1. The client secret is a password, so keep the file private.

### Docker Compose

Add this under `services.api.environment` in your `docker-compose.yaml`.

**Keycloak**

```yaml
KapitelShelf__OpenIdConnectProviders__0__Name: keycloak
KapitelShelf__OpenIdConnectProviders__0__DisplayName: Keycloak
KapitelShelf__OpenIdConnectProviders__0__Authority: https://keycloak.example.com/realms/myrealm
KapitelShelf__OpenIdConnectProviders__0__ClientId: kapitelshelf
KapitelShelf__OpenIdConnectProviders__0__ClientSecret: your-client-secret
```

**Authentik**

```yaml
KapitelShelf__OpenIdConnectProviders__0__Name: authentik
KapitelShelf__OpenIdConnectProviders__0__DisplayName: Authentik
KapitelShelf__OpenIdConnectProviders__0__Authority: https://authentik.example.com/application/o/kapitelshelf/
KapitelShelf__OpenIdConnectProviders__0__ClientId: your-client-id
KapitelShelf__OpenIdConnectProviders__0__ClientSecret: your-client-secret
```

Then run `docker compose up -d`.

To use several providers, number them: `__0__` for the first, `__1__` for the second, and so on.

### Helm

Add your providers to your values file. Remove the ones you do not need:

```yaml
global:
  openIdConnectProviders:
    - name: keycloak
      displayName: Keycloak
      authority: https://keycloak.example.com/realms/myrealm
      clientId: kapitelshelf
      clientSecret: your-client-secret
    - name: authentik
      displayName: Authentik
      authority: https://authentik.example.com/application/o/kapitelshelf/
      clientId: your-client-id
      clientSecret: your-client-secret
```

Then update KapitelShelf:

```bash
helm upgrade kapitelshelf KapitelShelf/KapitelShelf --namespace kapitelshelf --values values.yaml
```

### Docker (Standalone)

Add the same settings as for Docker Compose to the `docker run` command of the API, each with `-e`. For example: `-e KapitelShelf__OpenIdConnectProviders__0__Name=keycloak`. Then create the container again.

## 3. Log In and Approve Users

1. Open KapitelShelf. The login page now shows **Log in with Keycloak**, or the display name you chose.
2. Click it and log in at your provider. The first time, KapitelShelf tells you that your account is waiting for approval.
3. Log in as administrator with your KapitelShelf password and [approve the account](./references/accounts.md#approve-a-user).

Every new user needs this approval once.

> ℹ️ Keep at least one administrator with a KapitelShelf password. Then you can still log in when your provider is not available.

## Troubleshooting

| Problem                                        | What to do                                                                                                                                                                                            |
| ---------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| The login page does not show the provider      | Check that you added the settings to the **API** container and started it again.                                                                                                                      |
| KapitelShelf does not start                    | One of the five settings is missing or wrong. Check that the name only has lowercase letters, numbers, and hyphens, and that the authority starts with `https://`.                                    |
| The provider reports an invalid redirect URI   | Compare the [redirect addresses](#redirect-addresses) at your provider with the address of your API. Also check `KapitelShelf__Domain`.                                                                 |
| An error page after clicking the login button  | The KapitelShelf server cannot reach your provider. Check the authority, and that the server trusts the certificate of the provider.                                                                   |
| An error page after logging in at the provider | Check the client secret. With Authentik, also check that a **Signing Key** is selected and that the authority ends with `/`.                                                                           |
| "Your username is already used"                | Another account already has this username. Rename that account, or use a different username at the provider.                                                                                            |

For problems with approval or disabled accounts, see [Accounts and Login](./references/accounts.md#troubleshooting).
