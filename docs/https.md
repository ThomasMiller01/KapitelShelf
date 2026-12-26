# HTTPS and Reverse Proxy

HTTPS encrypts the connection to KapitelShelf, so nobody in between can read your password or take over your login.

## Do I Need HTTPS?

| How you use KapitelShelf                               | HTTPS                                             |
| ------------------------------------------------------ | ------------------------------------------------- |
| Only on the computer that runs it (`http://localhost`) | Not needed                                        |
| In the browser, only in your home network              | Recommended, but not strictly required            |
| Over the internet                                      | Required, otherwise others can read your password |
| With the Android app                                   | Required, the app does not connect without it     |

KapitelShelf does not provide HTTPS itself. A **reverse proxy** in front of it does.

## What You Need

- A domain that points to your server. The examples use `kapitelshelf.example.com`.
- A certificate that your devices trust. Caddy gets a free one for you, as long as ports 80 and 443 of your server are reachable from the internet.

> ⚠️ The Android app does not accept self-signed certificates.

The examples below open the website at `https://kapitelshelf.example.com` and the API at `https://kapitelshelf.example.com/api`.

## Docker

### 1. Set Up the Reverse Proxy

Choose one of the two examples. Both expect the reverse proxy to be installed directly on the server that runs KapitelShelf. If yours runs in a container, replace `localhost` with the IP address of the server.

#### Caddy (easiest)

Add this to your `Caddyfile` and reload Caddy. Caddy gets and renews the certificate for you.

```text
kapitelshelf.example.com {
    handle_path /api/* {
        reverse_proxy localhost:5261
    }

    handle {
        reverse_proxy localhost:5173
    }
}
```

#### nginx

Replace the paths to your certificate, then reload nginx.

```nginx
server {
    listen 443 ssl;
    server_name kapitelshelf.example.com;

    ssl_certificate     /path/to/fullchain.pem;
    ssl_certificate_key /path/to/privkey.pem;

    # allow uploading large books
    client_max_body_size 0;

    # allow the larger cookies of external logins
    proxy_buffer_size 16k;
    proxy_buffers 8 16k;

    location /api/ {
        proxy_pass http://localhost:5261/;
    }

    location / {
        proxy_pass http://localhost:5173;
    }
}
```

> ⚠️ Keep the `/` at the end of `http://localhost:5261/`. It removes `/api` before the request reaches KapitelShelf.

#### Other Reverse Proxies

Any reverse proxy works if it follows these rules:

- The website is at the top level of its domain, not in a subfolder.
- If the API is in a subfolder such as `/api`, the proxy removes this part before passing on the request.
- Large uploads are allowed. Otherwise, you cannot import large books.

You can also give the API its own address, such as `https://api.example.com`. Then nothing has to be removed.

### 2. Tell KapitelShelf Its New Addresses

Change the addresses in your `docker-compose.yaml`:

```yaml
services:
  frontend:
    environment:
      VITE_KAPITELSHELF_API: https://kapitelshelf.example.com/api

  api:
    environment:
      KapitelShelf__Domain: https://kapitelshelf.example.com/api
      KapitelShelf__FrontendDomain: https://kapitelshelf.example.com
```

Only change these three lines and keep the rest. Then run `docker compose up -d`.

With standalone Docker, create both containers again with these settings.

### 3. Close the Unencrypted Ports

Ports `5173` and `5261` still work without encryption. If your reverse proxy runs on the same server, make them reachable only from there:

```yaml
services:
  frontend:
    ports:
      - "127.0.0.1:5173:5173"

  api:
    ports:
      - "127.0.0.1:5261:5261"
```

In your router or firewall, only open the ports of the reverse proxy (80 and 443).

## Helm

Your ingress controller is the reverse proxy. Add a `tls` section and the annotations to both ingresses in your values file:

```yaml
frontend:
  ingress:
    enabled: true
    host: kapitelshelf.example.com
    path: /
    annotations:
      cert-manager.io/cluster-issuer: letsencrypt-prod
    tls:
      - hosts:
          - kapitelshelf.example.com
        secretName: kapitelshelf-tls

api:
  ingress:
    enabled: true
    host: kapitelshelf.example.com
    path: /api
    annotations:
      cert-manager.io/cluster-issuer: letsencrypt-prod
      # allow uploading large books
      nginx.ingress.kubernetes.io/proxy-body-size: "0"
      # allow the larger cookies of external logins
      nginx.ingress.kubernetes.io/proxy-buffer-size: 16k
    tls:
      - hosts:
          - kapitelshelf.example.com
        secretName: kapitelshelf-tls
```

This example uses [cert-manager](https://cert-manager.io/) to get the certificate. Replace `letsencrypt-prod` with the name of your issuer. If you already have a certificate, remove the `cert-manager.io` lines and enter the name of its Secret as `secretName`.

Then update KapitelShelf:

```bash
helm upgrade kapitelshelf KapitelShelf/KapitelShelf --namespace kapitelshelf --values values.yaml
```

> ⚠️ Always set `tls` on both ingresses. The chart uses it to decide whether the addresses of KapitelShelf start with `https://`.

## Check That It Works

1. Open `https://kapitelshelf.example.com`. Your browser shows no certificate warning.
2. Open `https://kapitelshelf.example.com/api/health/live`. The page shows `Healthy`.
3. Log in.

## After Changing Your Address

- **External login:** Change the [redirect addresses](./external-login.md#redirect-addresses) at your provider.
- **OneDrive:** Change the redirect URI of your Azure application.
- **Android app:** Tap **Change API URL** on the login page and enter the new address.

## Troubleshooting

| Problem                                              | What to do                                                                                                                                                     |
| ---------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| "KapitelShelf could not be reached"                  | Compare the three [addresses](./installation.md#set-your-addresses) with the one in your browser. All of them must start with `https://`.                      |
| "Your browser did not keep the login"                | Allow cookies. Check that the website and the API use the same domain, and that both use HTTPS.                                                                |
| `/api/health/live` shows the website or an error 404 | The reverse proxy does not pass `/api` on correctly. With nginx, check the `/` at the end of the API address.                                                  |
| Error 413 when importing a book                      | The reverse proxy limits the upload size. Raise the limit as shown above.                                                                                      |
| Error 502 after an external login                    | With nginx, add the `proxy_buffer` lines or the `proxy-buffer-size` annotation from above.                                                                     |
| The Android app does not connect                     | Open the address of the API with `/health/live` at the end in the browser of the device. If it shows a certificate warning, the app does not accept it either. |
