# Accounts and Login

Log in to KapitelShelf with a username and password, or with an external provider such as Keycloak. Administrators decide who gets access.

> ℹ️ Accounts are for logging in. [User Profiles](./user-profiles.md) store your personal reading settings and ratings.

The examples use `http://localhost:5261`. Replace it with the address of your KapitelShelf API. Run the commands in a terminal.

## Roles

| Role    | Access                                              |
| ------- | --------------------------------------------------- |
| `Admin` | Can log in and manage the accounts of other users.  |
| `User`  | Can log in.                                         |
| No role | Waiting for approval. Cannot log in.                |

## Log In with an External Provider

Your administrator first has to [set up the provider](../installation.md#external-login-openid-connect).

1. Open this address in your browser. Replace `keycloak` with the name of your provider.

   ```text
   http://localhost:5261/auth/providers/keycloak/login
   ```

2. Log in with your account at the provider.
3. The first time, you see a message that an administrator must approve your account. Once you are approved, open the address again to log in.

## Log In with Username and Password

```bash
curl -c cookies.txt -X POST http://localhost:5261/auth/login \
    -H "Content-Type: application/json" \
    -d '{"username": "admin", "password": "your-password"}'
```

If the command prints nothing, you are logged in. Your login is saved in `cookies.txt`. Keep this file private and delete it when you are done.

After five wrong passwords, the account is locked for 15 minutes.

## Approve a User

You approve users by giving them a role. The user must have tried to log in once before.

1. Log in as administrator with the command above.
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
| "An administrator must approve this account" | Ask an administrator to [approve you](#approve-a-user).                                                                          |
| "The first administrator must be created"    | [Create the first administrator](../quickstart.md#1-create-the-first-administrator-account), then log in again.                  |
| "Username is already taken"                  | Another account already uses this username. Use a different username at your provider.                                           |
| The provider reports an invalid redirect URI | Check the [redirect URI](../installation.md#1-prepare-keycloak) at the provider and the address of your KapitelShelf API.         |
