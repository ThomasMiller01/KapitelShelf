# Accounts and Login

Log in to KapitelShelf with a username and password, or with an external provider such as Keycloak or Authentik. Administrators decide who gets access.

> ℹ️ Accounts are for logging in. [User Profiles](./user-profiles.md) store your personal reading settings and ratings.

The very first administrator is created during the [setup](../quickstart.md#2-create-the-first-administrator-account).

## Roles

| Role          | Access                                                                                                                |
| ------------- | --------------------------------------------------------------------------------------------------------------------- |
| Administrator | Everything, including changing [Global Settings](./global-settings.md) and managing accounts of others.               |
| User          | Everything except these administrator areas. This includes adding, editing, and deleting books in the shared library. |
| No access     | Waiting for approval. Cannot log in.                                                                                  |

Your role belongs to your account. It stays the same when you switch between [User Profiles](./user-profiles.md).

> ⚠️ Every user can open every profile, and can add, edit, and delete books. Only give access to people you trust.

## Log In

KapitelShelf asks you to log in before you can select a profile.

### Log In with the Browser

1. Open the address of your KapitelShelf.
2. Enter your username and password and click **Log in**.

   ![Login page](../.attachments/references/accounts/login_page.png)

3. Select your [profile](./user-profiles.md).

### Log In with the Android App

1. [Install the app](../installation.md#android-app) and open it.
2. The first time, enter the address of your KapitelShelf API and tap **Continue**. Ask your administrator if you do not know it. It starts with `https://` and often ends with `/api`.
3. Enter your username and password and tap **Log in**.

   <img src="../.attachments/installation/mobile/login-page.png" alt="Login page in the Android app" width="300"/>

4. Select your [profile](./user-profiles.md).

### Good to Know

After five wrong passwords, the account is locked for 15 minutes.

You stay logged in for 14 days, even when you close the browser or the app.

When your session expires, KapitelShelf asks you to log in again and then returns to the page you were on.

### Use an External Provider

This works in the browser and in the app. Your administrator first has to [set up the provider](../external-login.md).

1. On the login page, click **Log in with ...** for your provider.
2. Log in with your account at the provider.
3. In the mobile app, the login opens in the browser and returns to the app afterwards.
4. The first time, the login page tells you that your account is waiting for approval. Once you are approved, open KapitelShelf and log in again.

## View Your Account

Open the profile menu in the top-right corner and click your profile name. Below your profile, the **Account** section shows your username, your role, and how you log in.

![Account section](../.attachments/references/accounts/account_section.png)

## Log Out

Open the profile menu in the top-right corner and click your profile name. Then click **Log out** in the **Account** section. You also find this button below the profile selection. Logging out also clears the active profile in this browser.

If you logged in with an external provider, you are also logged out there. This can log you out of other apps that use the same provider.

## Change Your Password

1. Open the profile menu in the top-right corner and click your profile name.
2. In the **Account** section, click **Change password**.
3. Enter your current password and a new one with at least 15 characters.

You stay logged in, but are logged out on all other devices.

If you log in with an external provider, change your password there instead. If you forgot your password, ask an administrator to [reset it](#reset-a-password). Are you the only administrator? See [Recover Administrator Access](#recover-administrator-access).

## Access Tokens

Access tokens connect AI assistants to your library. You create and revoke them under **Settings** > **Advanced** > **MCP**. See [Connect an AI Assistant](./mcp.md#2-create-an-access-token).

## Manage Accounts

Administrators manage all accounts under **Settings** > **Accounts**.

Accounts with a KapitelShelf password are listed first, followed by one list for each external provider.

![Manage accounts](../.attachments/references/accounts/manage_accounts.png)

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

## Recover Administrator Access

Can another administrator still log in? Then ask them to [reset your password](#reset-a-password) or [enable your account](#disable-or-delete-an-account). You do not need the steps below.

Did you enter a wrong password too often? Wait 15 minutes and try again.

If no administrator can log in anymore, you can restore access on the server. Your books and profiles are not affected.

> ⚠️ [Create a backup](../migrations.md#create-a-backup) first. These steps change the database directly.

### 1. Open the Database

**Docker Compose**: run this in the folder of your `docker-compose.yaml`:

```bash
docker compose exec postgres psql -U kapitelshelf -d kapitelshelf
```

**Helm** with the bundled database:

```bash
kubectl exec -it kapitelshelf-database-0 --namespace kapitelshelf -- psql -U kapitelshelf -d kapitelshelf
```

If you use your own database, connect to it with your usual tool. Replace the first `kapitelshelf` if you changed the database username.

### 2. Choose How to Recover

**Option A: Make another user an administrator.** Use this if someone with the role **User** can still log in. Replace `their-username` with the exact username, then paste this and press **Enter**:

```sql
UPDATE "AspNetUserRoles"
SET "RoleId" = (SELECT "Id" FROM "AspNetRoles" WHERE "Name" = 'Admin')
WHERE "UserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "UserName" = 'their-username');
```

It worked if you see `UPDATE 1`. If you see `UPDATE 0`, check the username. Enter `\q` to close the database. The user then logs out and in again, and can [reset your password](#reset-a-password).

**Option B: Start over with new accounts.** Use this if nobody can log in.

> ⚠️ This deletes **all accounts**. You have to create them again, and users of external providers have to be approved again.

1. Paste this and press **Enter**:

   ```sql
   BEGIN;
   DELETE FROM "AspNetUsers";
   UPDATE "AdminSetup" SET "Completed" = false, "CodeHash" = NULL;
   COMMIT;
   ```

2. Enter `\q` to close the database.
3. Restart the API:

   - Docker Compose: `docker compose restart api`
   - Helm: `kubectl rollout restart deployment/kapitelshelf-api --namespace kapitelshelf`

4. Open KapitelShelf. It shows the setup page again. [Get the setup code and create the administrator](../quickstart.md#2-create-the-first-administrator-account).

> ℹ️ To avoid this in the future, give a second person you trust the role **Administrator**.

## Troubleshooting

| Problem                                      | What to do                                                                                                                    |
| -------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| "Your account is waiting for approval"       | Ask an administrator to [approve you](#approve-a-user).                                                                       |
| "Your account is disabled"                   | Ask an administrator to [enable it](#disable-or-delete-an-account).                                                           |
| "Your username is already used"              | Another account already uses this username. Use a different username at your provider.                                        |
| The provider reports an invalid redirect URI | Check both [redirect addresses](../external-login.md#redirect-addresses) at the provider and the address of your KapitelShelf API.   |
| "KapitelShelf could not be reached"          | Check that KapitelShelf is running and knows [its addresses](../installation.md#set-your-addresses). The Android app also needs [HTTPS](../https.md). |
| "Your browser did not keep the login"        | Allow cookies for KapitelShelf. If that does not help, check [its addresses](../installation.md#set-your-addresses).      |
