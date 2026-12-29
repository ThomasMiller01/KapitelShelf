# Upgrading KapitelShelf

This guide shows you how to update KapitelShelf to a newer version without losing data.

1. Read the sections below for every version between your current and the new one. Some need extra steps.
   - [v0.6.0: accounts and login](#migrating-to-v060)
   - [v0.4.0: new Helm database](#migrating-to-v040)
2. [Create a backup](#create-a-backup).
3. [Update](#update).

You see your current version under **Settings** > **About**. Up to v0.5.3, it is at the bottom of the sidebar.

## Create a Backup

A backup has two parts: the database, and the data folder with your book files.

### Docker Compose

Run this in the folder of your `docker-compose.yaml`:

```bash
docker compose exec postgres pg_dump -U kapitelshelf -d kapitelshelf -Fc -f /tmp/kapitelshelf.dump
docker compose cp postgres:/tmp/kapitelshelf.dump ./kapitelshelf.dump
docker compose cp api:/var/lib/kapitelshelf/data ./data-backup
```

You now have the file `kapitelshelf.dump` and the folder `data-backup`. Keep both in a safe place.

### Helm

With the bundled database:

```bash
kubectl exec kapitelshelf-database-0 --namespace kapitelshelf -- pg_dump -U kapitelshelf -d kapitelshelf -Fc -f /tmp/kapitelshelf.dump
kubectl cp kapitelshelf/kapitelshelf-database-0:/tmp/kapitelshelf.dump ./kapitelshelf.dump
```

Also back up the volume `kapitelshelf-data` with the tool of your cluster or storage.

### Your Own Database

Back up the database `kapitelshelf` with your usual tool, and copy the data folder of the API.

## Update

Always update the website, the API, and the Android app to the same version. KapitelShelf updates its database on the first start, which can take a moment.

**Docker Compose**

```bash
docker compose pull
docker compose up -d
```

If you use fixed version tags, change them in your `docker-compose.yaml` first.

**Helm**

```bash
helm repo update
helm upgrade kapitelshelf KapitelShelf/KapitelShelf --namespace kapitelshelf --values values.yaml
```

Replace the first `kapitelshelf` if your release has a different name. `helm list -A` shows it.

**Docker (Standalone)**

Run `docker pull` for both images, remove both containers, and create them again with the same settings and the same data folder.

**Android app**

Install the [new version](./installation.md#android-app) over the old one.

## Migrating to v0.6.0

From this version on, everyone has to log in to use KapitelShelf.

**What stays the same:** your books, user profiles, ratings, reading progress, and settings.

**Libraries:** every profile now has [its own library](./references/library-and-search.md#your-library). All existing series are added to the libraries of all existing profiles, and existing cloud storages add new series to all of them. Nothing disappears, and everyone can then remove the series they do not want.

**What is new:** there are [accounts](./references/accounts.md) in addition to user profiles. An account is for logging in. After the login, you select your profile as before. Accounts and profiles are not connected, so existing profiles do not turn into accounts.

### 1. Prepare

1. [Create a backup](#create-a-backup). You need it if you want to go back.
2. **Docker only:** Do you open KapitelShelf with anything other than `http://localhost:5173`? Then check all three [addresses](./installation.md#set-your-addresses). `KapitelShelf__FrontendDomain` is new. Without it, the login usually does not work.
3. Do you use KapitelShelf over the internet? Then [set up HTTPS](./https.md) first, because passwords are now sent to it.

### 2. Update and Create the Administrator

1. [Update KapitelShelf](#update).
2. Open KapitelShelf. It shows the setup page.
3. [Get the setup code and create the administrator](./quickstart.md#2-create-the-first-administrator-account). Until you do this, nobody can use KapitelShelf.
4. Select your profile and check that your books are there.

### 3. Give Others Access

1. [Create an account](./references/accounts.md#create-an-account) for each person, or [connect an external login](./external-login.md).
2. Ask everyone with the Android app to update it. Older versions of the app cannot log in.
3. Do you use your own scripts with KapitelShelf? They now have to log in, too.

### Go Back to the Previous Version

The previous version cannot use the updated database, so you have to restore your backup.

> ⚠️ Everything you changed since the backup is lost.

With Docker Compose:

1. Stop KapitelShelf and restore the database:

   ```bash
   docker compose stop api
   docker compose cp ./kapitelshelf.dump postgres:/tmp/kapitelshelf.dump
   docker compose exec postgres dropdb -U kapitelshelf --force kapitelshelf
   docker compose exec postgres createdb -U kapitelshelf kapitelshelf
   docker compose exec postgres pg_restore -U kapitelshelf -d kapitelshelf --exit-on-error /tmp/kapitelshelf.dump
   ```

2. In your `docker-compose.yaml`, set the tag of both images to your previous version, for example `0.5.3`.
3. Run `docker compose up -d`.

With Helm, stop the API, restore the database in the same way, and install your previous chart version with `helm upgrade` and `--version`.

## Migrating to v0.4.0

> ℹ️ This only affects Helm installations. With Docker, there is nothing to do.

In v0.4.0, the chart changes the bundled database from the deprecated Bitnami PostgreSQL subchart (PostgreSQL 17) to the official PostgreSQL image (PostgreSQL 18), enabled by default. The new database uses a different persistent volume; its volume cannot be used directly by the old server.

### External PostgreSQL

No data dump is needed. Keep the database name and credentials, set `global.deployDatabase` and `global.deployPostgresql` to `false`, and move the connection settings:

| Previous setting                  | New setting              |
| --------------------------------- | ------------------------ |
| `postgresql.auth.username`        | `database.auth.username` |
| `postgresql.auth.password`        | `database.auth.password` |
| `postgresql.primary.service.host` | `database.service.host`  |
| `postgresql.primary.service.port` | `database.service.port`  |

KapitelShelf connects to a database named `kapitelshelf`. Keep `database.name` set to that value.

```yaml
global:
  deployDatabase: false
  deployPostgresql: false

database:
  name: kapitelshelf
  auth:
    username: <CURRENT_POSTGRESQL_USERNAME>
    password: <CURRENT_POSTGRESQL_PASSWORD>
  service:
    host: <CURRENT_POSTGRESQL_HOST>
    port: 5432
```

### Bitnami PostgreSQL

The bundled server uses PostgreSQL 18 and a new PVC. Migrate with a logical dump and restore; never attach the Bitnami PVC. Schedule downtime, block user traffic, and back up both the database and API data PVC (by default, `kapitelshelf-data`). Keep the Bitnami PVC and dump until the new database is verified.

The commands use the chart defaults: workload namespace `kapitelshelf`, database user `kapitelshelf`, and new pod `kapitelshelf-database-0`. Run `helm list -A` to find your release name and Helm namespace; use them for `<release>` and `<release-namespace>`. The Bitnami subchart runs in the Helm namespace; the API and new bundled database run in `global.namespace`. The old Bitnami pod depends on the release, so the first command lists it. If you changed `global.namespace`, `nameOverride`, or the database username, use those configured values. Keep the existing database password.

1. **Export the database.** Run in Bash and replace the placeholders:

```bash
kubectl get pods --namespace '<release-namespace>' \
  --selector "app.kubernetes.io/instance=<release>,app.kubernetes.io/name=postgresql,app.kubernetes.io/component=primary"
OLD_DATABASE_POD='<pod name from the output above>'
kubectl exec --stdin --tty --namespace '<release-namespace>' "$OLD_DATABASE_POD" -- \
  pg_dump --username kapitelshelf --dbname kapitelshelf --format custom --file /tmp/kapitelshelf.dump
kubectl cp "<release-namespace>/$OLD_DATABASE_POD:/tmp/kapitelshelf.dump" ./kapitelshelf.dump
pg_restore --list ./kapitelshelf.dump > /dev/null
```

2. **Switch to the bundled database.** Remove the old `postgresql:` subchart values, add this block to your existing values file with the same credentials, then upgrade to chart v0.4.0:

```yaml
global:
  deployDatabase: true
  deployPostgresql: false

database:
  name: kapitelshelf
  auth:
    username: kapitelshelf
    password: <CURRENT_POSTGRESQL_PASSWORD>
```

```bash
helm upgrade '<release>' KapitelShelf/KapitelShelf \
  --namespace '<release-namespace>' --version 0.4.0 --values values.yaml
```

Keep traffic blocked. After Helm returns, stop the API and wait for the new database:

```bash
kubectl scale deployment/kapitelshelf-api --replicas=0 --namespace kapitelshelf
kubectl rollout status deployment/kapitelshelf-api --namespace kapitelshelf --timeout=5m
kubectl rollout status statefulset/kapitelshelf-database --namespace kapitelshelf --timeout=10m
```

```bash
kubectl cp ./kapitelshelf.dump kapitelshelf/kapitelshelf-database-0:/tmp/kapitelshelf.dump
kubectl exec --namespace kapitelshelf kapitelshelf-database-0 -- \
  pg_restore --username kapitelshelf --dbname kapitelshelf \
  --clean --if-exists --no-owner --no-acl --exit-on-error --single-transaction \
  /tmp/kapitelshelf.dump

kubectl scale deployment/kapitelshelf-api --replicas=1 --namespace kapitelshelf
kubectl rollout status deployment/kapitelshelf-api --namespace kapitelshelf --timeout=5m
```

The API applies pending schema migrations when it starts. Verify API health and library contents before allowing traffic. If restore fails, keep the API stopped. Before new writes reach PostgreSQL 18, you can switch back to Bitnami; afterward, restore the backup or use a separately tested reverse migration. Never use the PostgreSQL 18 data directory with PostgreSQL 17.
