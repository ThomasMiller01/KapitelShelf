# KapitelShelf

KapitelShelf helm chart for deploying the KapitelShelf application stack, including optional PostgreSQL database support. Provides a flexible setup for both self-contained and external database configurations.

![Version: 0.7.0](https://img.shields.io/badge/Version-0.7.0-informational?style=flat-square) 

**Homepage:** <https://github.com/ThomasMiller01/KapitelShelf>

## Additional Information

This Helm chart is primarily intended to deploy **KapitelShelf**, including all necessary components like the frontend and API components.

## Installing the Chart

```console
$ helm repo add KapitelShelf https://thomasmiller01.github.io/KapitelShelf/helm
$ helm repo update
$ helm install kapitelshelf KapitelShelf/KapitelShelf --namespace kapitelshelf --create-namespace --values values.yaml
```

Then [create the first administrator account](../../docs/quickstart.md#2-create-the-first-administrator-account). For a step-by-step guide, see the [Installation Guide](../../docs/installation.md#helm). You can find example values files in [Examples](../../examples/README.md#helm).

To update an existing installation, see the [Upgrade and Migration Guide](../../docs/migrations.md).

### Login and HTTPS

- **HTTPS:** Set `frontend.ingress.tls` and `api.ingress.tls`. Required for the Android app. See [HTTPS and Reverse Proxy](../../docs/https.md#helm).
- **External login:** Add Keycloak, Authentik, or another provider to `global.openIdConnectProviders`. See [External Login](../../docs/external-login.md).
- **Lost access:** See [Recover Administrator Access](../../docs/references/accounts.md#recover-administrator-access).

### Configure the Database

KapitelShelf requires a **PostgreSQL** database.

This chart supports **three database configurations**, depending on your environment:

1. **Bundled PostgreSQL (recommended for simple setups)**
2. **Bitnami PostgreSQL subchart (deprecated)**
3. **External PostgreSQL database**

#### 1. Bundled PostgreSQL

The chart includes a **lightweight bundled PostgreSQL deployment** based on the official PostgreSQL Docker image.  
This option provides a simple, self-contained setup without requiring any external database infrastructure.

The bundled database is enabled by default.

#### 2. Bitnami PostgreSQL (Deprecated)

Previous versions of KapitelShelf used the [Bitnami PostgreSQL](https://artifacthub.io/packages/helm/bitnami/postgresql) Helm chart.

This option is **deprecated** and will be removed in a future release.

To enable it temporarily:

- Set `global.deployDatabase=false`
- Set `global.deployPostgresql=true`

#### 3. External PostgreSQL

If you already have a PostgreSQL instance available, KapitelShelf can connect to an **external database** instead.

To use an external database:

- Set `global.deployDatabase=false`
- Configure the connection settings under:

```yaml
database:
  auth:
    username: <YOUR_POSTGRESQL-USERNAME>
    password: <YOUR_POSTGRESQL-PASSWORD>

  service:
    host: <YOUR-POSTGRESQL-HOST>
    port: <YOUR-POSTGRESQL-PORT>
```

You can find an example in [examples/external-database.values.yaml](../../examples/helm/external-database.values.yaml).

### Configure AI

Optional AI‑powered features can be deployed alongide KapitelShelf by enabling the bundled [Otwld Ollama](https://github.com/otwld/ollama-helm) subchart. These features are disabled by default and depend on an external AI service, as KapitelShelf itself does _not_ host or run any models.

To use the bundled Ollama subchart:

- Set `global.deployOllama=true`

**Additionally**, refer to the [AI Quickstart Documentation](../../docs/ai.md) for the **remaining setup.**

> The **Ollama Server URL** is `http://<release name>-ollama:11434`, for example `http://kapitelshelf-ollama:11434`.

### Configure Reader Translation

Set `global.deployLibreTranslate=true` to deploy LibreTranslate for the book reader. The chart connects the KapitelShelf API to the internal service automatically. LibreTranslate is disabled by default.

The bundled service downloads English, German, and Russian models by default and stores them on a persistent volume. Set `libretranslate.languages` to a comma-separated list to download other languages. Models already stored on the volume can remain available. The first download can take several minutes.

### Configure the Reader Dictionary

Set `global.deployWiktApi=true` to deploy WiktApi with the server and importer images built from the upstream [WiktApi source](https://github.com/TheAlexLichter/wiktionary-api) for each KapitelShelf release. The chart uses images tagged with its app version. To use an existing self-hosted instance, leave bundled WiktApi disabled and set `wiktapi.externalBaseUrl`.

The bundled deployment imports English, German, and Russian on first startup and reuses the database on its persistent volume. Set `wiktapi.editions` before the first import to choose other editions. Allow time and disk space for the initial download and import. If the importer is repeatedly killed because it exceeds its memory limit, increase `wiktapi.initResources.limits.memory`.

## Requirements

| Repository | Name | Version |
|------------|------|---------|
| https://charts.bitnami.com/bitnami | postgresql | 16.6.6 |
| https://helm.otwld.com | ollama | 1.48.0 |

## Values

### Api Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| api.image.pullPolicy | string | `"IfNotPresent"` | Docker [imagePullPolicy](https://kubernetes.io/docs/concepts/containers/images/#pre-pulled-images) |
| api.image.repository | string | `"thomasmiller01/kapitelshelf-api"` | Docker image repository |
| api.image.tag | string | `"0.7.0"` | Docker image tag |
| api.ingress.annotations | object | `{}` | Additional annotations<br /> e.g. `cert-manager.io/cluster-issuer: "letsencrypt-prod"` |
| api.ingress.enabled | bool | `false` | Whether to enable an ingress resource for the api |
| api.ingress.host | string | `nil` | Hostname for the api ingress<br /> e.g. `"api.example.com"` |
| api.ingress.path | string | `"/"` | Path under the host to route to the api service |
| api.ingress.tls | list | `[]` | TLS configuration for the Api ingress<br /> e.g.<br /> tls:<br />   - hosts:<br />       - api.example.com<br /> |
| api.resources.limits | object | `{"cpu":"500m","memory":"1Gi"}` | Sets the api container resources limits |
| api.resources.requests | object | `{"cpu":"250m","memory":"512Mi"}` | Sets the api container resources requests |
| api.service.port | int | `5261` | Api port |

### Database Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| database.auth.password | string | `"kapitelshelf"` | PostgreSQL database password **(Change this for production!)** |
| database.auth.username | string | `"kapitelshelf"` | PostgreSQL database username **(Change this for production!)** |
| database.persistence.size | string | `"20Gi"` | Size of the PostgreSQL storage |
| database.persistence.storageClass | string | `nil` | Storage class for the PostgreSQL persistent volume claim<br /> Will use the cluster default storage class if not set |
| database.resources.limits | object | `{"memory":"2Gi"}` | Sets the PostgreSQL container resources limits |
| database.service.host | string | `nil` | Sets the PostgreSQL host, if you're using an external PostgreSQL.<br /> Will be ignored, if `global.deployDatabase=true` |
| database.service.port | int | `5432` | TCP port the PostgreSQL service will listen on |

### Frontend Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| frontend.image.pullPolicy | string | `"IfNotPresent"` | Docker [imagePullPolicy](https://kubernetes.io/docs/concepts/containers/images/#pre-pulled-images) |
| frontend.image.repository | string | `"thomasmiller01/kapitelshelf-frontend"` | Docker image repository |
| frontend.image.tag | string | `"0.7.0"` | Docker image tag |
| frontend.ingress.annotations | object | `{}` | Additional annotations<br /> e.g. `cert-manager.io/cluster-issuer: "letsencrypt-prod"` |
| frontend.ingress.enabled | bool | `false` | Whether to enable an ingress resource for the frontend |
| frontend.ingress.host | string | `nil` | Hostname for the frontend ingress<br /> e.g. `"frontend.example.com"` |
| frontend.ingress.path | string | `"/"` | Path under the host to route to the frontend service |
| frontend.ingress.tls | list | `[]` | TLS configuration for the frontend ingress<br /> e.g.<br /> tls:<br />   - hosts:<br />       - frontend.example.com<br /> |
| frontend.resources.limits | object | `{"cpu":"500m","memory":"512Mi"}` | Sets the frontend container resources limits   |
| frontend.resources.requests | object | `{"cpu":"50m","memory":"128Mi"}` | Sets the frontend container resources requests  |
| frontend.service.port | int | `5173` | Frontend port |

### Global Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| global.deployDatabase | bool | `true` | Whether to deploy a bundled PostgreSQL database.<br /> Set to `false` if you want KapitelShelf to connect to your own external PostgreSQL database |
| global.deployLibreTranslate | bool | `false` | Whether to deploy bundled LibreTranslate for book reader translations |
| global.deployOllama | bool | `false` | Whether to deploy a bundled Ollama instance using the Otwld Ollama subchart.<br /> Set to `true` if you want to use AI features with selfhosted Ollama.<br /> See [AI: Ollama Provider](../../docs/ai.md#ollama-provider) for more information. |
| global.deployPostgresql | bool | `false` | [DEPRECATED] Whether to deploy a bundled PostgreSQL instance using the Bitnami PostgreSQL subchart.<br /> Set to `false` if you want KapitelShelf to connect to your own external PostgreSQL database |
| global.deployWiktApi | bool | `false` | Whether to deploy bundled WiktApi for book reader definitions |
| global.namespace | string | `"kapitelshelf"` | The helm chart will be deployed into this namespace |
| global.openIdConnectProviders | list | `[]` | External OpenID Connect login providers, e.g. Keycloak.<br /> See [External Login](../../docs/external-login.md) for more information.<br /> e.g.<br /> openIdConnectProviders:<br />   - name: keycloak<br />     displayName: Keycloak<br />     authority: https://keycloak.example.com/realms/myrealm<br />     clientId: kapitelshelf<br />     clientSecret: my-client-secret<br /> |
| global.storage.size | string | `"20Gi"` | Size of the KapitelShelf storage |

### LibreTranslate Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| libretranslate.image.pullPolicy | string | `"IfNotPresent"` | Docker image pull policy |
| libretranslate.image.repository | string | `"libretranslate/libretranslate"` | Docker image repository |
| libretranslate.image.tag | string | `"v1.10.0"` | Docker image tag |
| libretranslate.languages | string | `"en,de,ru"` | Comma-separated language codes for model downloads. An empty string loads all available models. |
| libretranslate.persistence.size | string | `"10Gi"` | Size of the LibreTranslate model storage |
| libretranslate.persistence.storageClass | string | `nil` | Storage class for LibreTranslate models. Uses the cluster default if unset. |
| libretranslate.resources.limits | object | `{"cpu":"1","memory":"2Gi"}` | LibreTranslate resource limits |
| libretranslate.resources.requests | object | `{"cpu":"100m","memory":"1Gi"}` | LibreTranslate resource requests |
| libretranslate.service.port | int | `5000` | Port of the internal LibreTranslate service |

### Ollama Values _[SubChart]_

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| ollama.gpu.enabled | bool | `false` | Enable GPU integration, see [Otwld Ollama Helm Values](https://github.com/otwld/ollama-helm?tab=readme-ov-file#helm-values) for more information |
| ollama.persistentVolume.size | string | `"20Gi"` | Size of the Ollama storage |
| ollama.resources.limits | object | `{"memory":"8Gi"}` | Sets the Ollama container resources limits |
| ollama.resources.requests | object | `{"memory":"4Gi"}` | Sets the Ollama container resources requests |

### [DEPRECATED] PostgreSQL Values _[SubChart]_

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| postgresql.auth.password | string | `"kapitelshelf"` | PostgreSQL database password **(Change this for production!)** |
| postgresql.auth.username | string | `"kapitelshelf"` | PostgreSQL database username **(Change this for production!)** |
| postgresql.primary.persistence.size | string | `"20Gi"` | Size of the PostgreSQL storage |
| postgresql.primary.resources.limits | object | `{"memory":"2Gi"}` | Sets the PostgreSQL container resources limits |
| postgresql.primary.service.host | string | `nil` | Sets the PostgreSQL host, if you're using an external PostgreSQL.<br /> Will be ignored, if `global.deployPostgres=true` |
| postgresql.primary.service.port | int | `5432` | TCP port the PostgreSQL service will listen on |

### WiktApi Values

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| wiktapi.editions | string | `"en,de,ru"` | Comma-separated Wiktionary editions to import on first startup |
| wiktapi.externalBaseUrl | string | `nil` | Base URL of an existing self-hosted WiktApi instance. Used when bundled WiktApi is disabled. |
| wiktapi.image.pullPolicy | string | `"IfNotPresent"` | Docker image pull policy |
| wiktapi.image.repository | string | `"thomasmiller01/kapitelshelf-wiktapi"` | WiktApi server image repository |
| wiktapi.image.tag | string | `"0.7.0"` | WiktApi server image tag |
| wiktapi.initImage.pullPolicy | string | `"IfNotPresent"` | Docker image pull policy for the importer |
| wiktapi.initImage.repository | string | `"thomasmiller01/kapitelshelf-wiktapi-init"` | WiktApi importer image repository |
| wiktapi.initImage.tag | string | `"0.7.0"` | WiktApi importer image tag |
| wiktapi.initResources.limits | object | `{"cpu":"1","memory":"2Gi"}` | Dictionary importer resource limits |
| wiktapi.initResources.requests | object | `{"cpu":"500m","memory":"1Gi"}` | Dictionary importer resource requests |
| wiktapi.persistence.size | string | `"50Gi"` | Storage for the dictionary database and initial import files |
| wiktapi.persistence.storageClass | string | `nil` | Storage class for the WiktApi database. Uses the cluster default if unset. |
| wiktapi.resources.limits | object | `{"cpu":"500m","memory":"2Gi"}` | WiktApi server resource limits |
| wiktapi.resources.requests | object | `{"cpu":"100m","memory":"1Gi"}` | WiktApi server resource requests |
| wiktapi.service.port | int | `3000` | Port of the internal WiktApi service |

## Source Code

* <https://github.com/ThomasMiller01/KapitelShelf/tree/main/helm/kapitelshelf>


----------------------------------------------
Autogenerated from chart metadata using [helm-docs v1.14.2](https://github.com/norwoodj/helm-docs/releases/v1.14.2)
