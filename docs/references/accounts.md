# Accounts and Login

Log in to KapitelShelf with a username and password, or with an external provider such as Keycloak. Administrators decide who gets access.

> ℹ️ Accounts are for logging in. [User Profiles](./user-profiles.md) store your personal reading settings and ratings.

## Roles

| Role    | Access                                                                                                                |
| ------- | --------------------------------------------------------------------------------------------------------------------- |
| `Admin` | Everything, including changing [Global Settings](./global-settings.md) and managing accounts of others.               |
| `User`  | Everything except these administrator areas. This includes adding, editing, and deleting books in the shared library. |
| No role | Waiting for approval. Cannot log in.                                                                                  |

Your role belongs to your account. It stays the same when you switch between [User Profiles](./user-profiles.md).

> ℹ️ The KapitelShelf API checks the login and role as well. Scripts that use the API also have to log in, see [Approve a User](#approve-a-user) for an example. Without a login, only the login itself, the first setup, and the health checks are available.

> ⚠️ The mobile app does not support logging in yet. It cannot load any data from this version of the KapitelShelf API. Use the web app in the browser of your device instead.

## Log In

KapitelShelf asks you to log in before you can select a profile.

1. Open KapitelShelf in your browser.
2. Enter your username and password and click **Log in**.

After five wrong passwords, the account is locked for 15 minutes.

You stay logged in when you reload the page. When your session expires, KapitelShelf asks you to log in again and then returns to the page you were on.

### Use an External Provider

Your administrator first has to [set up the provider](../installation.md#external-login-openid-connect).

1. On the login page, click **Log in with ...** for your provider.
2. Log in with your account at the provider.
3. The first time, the login page tells you that your account is waiting for approval. Once you are approved, open KapitelShelf and log in again.

## View Your Account

Open the profile menu in the top-right corner and click your profile name. Below your profile, the **Account** section shows your username, your role, and how you log in.

## Log Out

Open the profile menu in the top-right corner and click **Log out**. You also find this button below the profile selection. Logging out also clears the active profile in this browser.

If you logged in with an external provider, you are also logged out there. This can log you out of other apps that use the same provider.

## Approve a User

You approve users by giving them a role. The user must have tried to log in once before.

The commands below use `http://localhost:5261`. Replace it with the address of your KapitelShelf API and run them in a terminal.

1. Log in as administrator:

   ```bash
   curl -c cookies.txt -X POST http://localhost:5261/auth/login \
       -H "Content-Type: application/json" \
       -d '{"username": "admin", "password": "your-password"}'
   ```

   If the command prints nothing, you are logged in. Your login is saved in `cookies.txt`. Keep this file private and delete it when you are done.

2. List all accounts and copy the `id` of the user. Users waiting for approval have the role `null`.

   ```bash
   curl -b cookies.txt http://localhost:5261/accounts
   ```

3. Give the user a role, either `User` or `Admin`. Replace `account-id` with the `id` you copied.

   ```bash
   curl -b cookies.txt -X PUT http://localhost:5261/accounts/account-id/role \
       -H "Content-Type: application/json" \
       -d '{"role": "User"}'
   ```

4. Ask the user to log in again.

## Change or Remove Access

Use the same command as in step 3 above with a different role. To remove access, use `{"role": null}`.

If the user is currently logged in, the change can take up to 30 minutes. You cannot change your own role.

## Troubleshooting

| Problem                                      | What to do                                                                                                                       |
| -------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| "Your account is waiting for approval"       | Ask an administrator to [approve you](#approve-a-user).                                                                          |
| "Your username is already used"              | Another account already uses this username. Use a different username at your provider.                                           |
| The provider reports an invalid redirect URI | Check both [redirect URIs](../installation.md#1-prepare-keycloak) at the provider and the address of your KapitelShelf API.         |
| "KapitelShelf could not be reached"          | Check that the API is running and that KapitelShelf knows the [address of the frontend](../installation.md#frontend-address).    |
| "Your browser did not keep the login"        | Allow cookies for KapitelShelf. Also check that `KapitelShelf__Domain` is the address your browser uses to open the API.         |
