# Examples

This directory contains example configurations to help you get started with deploying **KapitelShelf**.

## docker-compose

Under [examples/docker-compose](./docker-compose/) you'll find a ready-to-use `docker-compose.yaml` file. Follow the [Docker Compose installation](../docs/installation.md#docker-compose) to use it.

## Helm

Under [examples/helm](./helm/) you'll find these example values files. Follow the [Helm installation](../helm/kapitelshelf/README.md#installing-the-chart) to use one.

| File                                                                      | Use it for                                                             |
| ------------------------------------------------------------------------- | ---------------------------------------------------------------------- |
| [basic.values.yaml](./helm/basic.values.yaml)                             | A simple installation with the bundled database.                       |
| [external-database.values.yaml](./helm/external-database.values.yaml)     | Using your own PostgreSQL database.                                    |
| [full-example.values.yaml](./helm/full-example.values.yaml)               | HTTPS, external login, translations, and dictionary.                   |
