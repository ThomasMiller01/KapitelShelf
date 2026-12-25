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

> ℹ️ The KapitelShelf API checks the login and role as well. Scripts that use the API also have to log in.

## Log In

KapitelShelf asks you to log in before you can select a profile.

1. Open KapitelShelf in your browser or in the [mobile app](../installation.md#mobile-android).
2. Enter your username and password and click **Log in**.

After five wrong passwords, the account is locked for 15 minutes.

You stay logged in for 14 days, even when you close the browser or the app.

When your session expires, KapitelShelf asks you to log in again and then returns to the page you were on.

### Use an External Provider

Your administrator first has to [set up the provider](../installation.md#external-login-openid-connect).

1. On the login page, click **Log in with ...** for your provider.
2. Log in with your account at the provider.
3. In the mobile app, the login opens in the browser and returns to the app afterwards.
4. The first time, the login page tells you that your account is waiting for approval. Once you are approved, open KapitelShelf and log in again.

## View Your Account

Open the profile menu in the top-right corner and click your profile name. Below your profile, the **Account** section shows your username, your role, and how you log in.

## Log Out

Open the profile menu in the top-right corner and click **Log out**. You also find this button below the profile selection. Logging out also clears the active profile in this browser.

If you logged in with an external provider, you are also logged out there. This can log you out of other apps that use the same provider.

## Change Your Password

1. Open the profile menu in the top-right corner and click your profile name.
2. In the **Account** section, click **Change password**.
3. Enter your current password and a new one with at least 15 characters.

You stay logged in, but are logged out on all other devices.

If you log in with an external provider, change your password there instead. If you forgot your password, ask an administrator to [reset it](#reset-a-password).

## Manage Accounts

Administrators manage all accounts under **Settings** > **Accounts** in the sidebar.

Accounts with a KapitelShelf password are listed first, followed by one list for each external provider.

There is no public registration. New users get access in one of two ways:

- You [create an account](#create-an-account) for them.
- They log in with an external provider and you [approve them](#approve-a-user).

All changes apply immediately. Changing the username, role, or password of a user, or disabling or deleting the account, logs the user out everywhere.

> ℹ️ KapitelShelf always keeps at least one active administrator. You cannot change the role of your own account, disable it, or delete it. Another administrator has to do this.

### Create an Account

1. Click **Create account** above the **KapitelShelf** list.
2. Enter a username and a password with at least 15 characters, and select a role.
3. Tell the user the username and password. They can [change the password](#change-your-password) after logging in.

### Approve a User

Users who log in with an external provider for the first time are shown as **Waiting for approval**. KapitelShelf also sends a [notification](./notifications.md) to all user profiles when such an account is created.

1. Click **Approve** next to the user.
2. Select a role and click **Approve**.
3. Ask the user to log in again.

### Change the Username or Role

Click **Edit** next to the user. The username of an external account is managed by its provider and cannot be changed here.

To remove access, select the role **No access**. The account then waits for approval again.

### Reset a Password

Open the three-dot menu next to the user, click **Reset password**, enter a new password, and tell it to the user. This also unlocks an account that is locked after too many wrong passwords.

Accounts from an external provider have no password in KapitelShelf.

### Disable or Delete an Account

Open the three-dot menu next to the user:

- **Disable** blocks the user from logging in until you enable the account again.
- **Delete** removes the account permanently. Books and [User Profiles](./user-profiles.md) are kept.

> ⚠️ A deleted user of an external provider can log in there again, which creates a new account waiting for approval. Disable the account to block the user permanently.

## Troubleshooting

| Problem                                      | What to do                                                                                                                    |
| -------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| "Your account is waiting for approval"       | Ask an administrator to [approve you](#approve-a-user).                                                                       |
| "Your account is disabled"                   | Ask an administrator to [enable it](#disable-or-delete-an-account).                                                           |
| "Your username is already used"              | Another account already uses this username. Use a different username at your provider.                                        |
| The provider reports an invalid redirect URI | Check both [redirect URIs](../installation.md#1-prepare-keycloak) at the provider and the address of your KapitelShelf API.   |
| "KapitelShelf could not be reached"          | Check that the API is running and that KapitelShelf knows the [address of the frontend](../installation.md#frontend-address). |
| "Your browser did not keep the login"        | Allow cookies for KapitelShelf. Also check that `KapitelShelf__Domain` is the address your browser uses to open the API.      |
