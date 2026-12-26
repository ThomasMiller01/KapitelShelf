# AI Quickstart in KapitelShelf

KapitelShelf supports optional AI-powered features such as **semantic search** and **automatic metadata generation**.

> ℹ️ Important
>
> - KapitelShelf **does not run AI models itself**
> - You must provide and run an external AI service

> ⚠️ Current limitation  
> At the moment, **only Ollama is supported**.  
> Support for OpenAI and additional providers will be added in the future.

## What you need

To use AI features in KapitelShelf, you must set up **one supported AI provider** and make sure the KapitelShelf server can reach it.

### Ollama provider

You need a **running Ollama server**, which can be hosted:

- locally on your machine
- on a server in your network
- inside a Docker container

KapitelShelf does not care **where** Ollama runs, it only needs an address it can open.

For docker-based setups, see the official Ollama documentation: [docs.ollama.com](https://docs.ollama.com/docker).

## Configure AI in KapitelShelf

Once Ollama is running, configure it in KapitelShelf:

In **KapitelShelf -> Settings -> General -> AI**:

1. Under **AI Provider**, select **Ollama**
2. Enter the Ollama server URL, for example: `http://host.docker.internal:11434`. With the bundled Ollama, use `http://ollama:11434` for the Docker Compose example, or `http://<release name>-ollama:11434` for Helm, for example `http://kapitelshelf-ollama:11434`
3. KapitelShelf will automatically try the configuration

No API key is required when using Ollama.

## How to verify AI features work

If the configuration is valid, a green **"Configured"** badge will be shown:

![AI Configured](./.attachments/ai/ai_configured.png)

You can now use AI-powered features such as semantic search.

## Troubleshooting

If AI features do not work as expected:

- Ensure the Ollama server is running
- Verify the configured URL is reachable from the KapitelShelf server
- Check the logs of the KapitelShelf API for connection or timeout errors
