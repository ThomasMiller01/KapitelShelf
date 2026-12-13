# Third-party services and software

KapitelShelf uses external services for book data and optional features. It also relies on open-source libraries, fonts, and tools to run and build the app.

## Book data and integrations

| Third party                                                                               | How KapitelShelf uses it                                                                                                                       |
| ----------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| [rclone](https://rclone.org/)                                                             | Uses rclone to import and synchronise books from the configured cloud folder.                                                                  |
| [LibreTranslate](https://de.libretranslate.com/)                                          | Translates selected text in the reader through a configured LibreTranslate instance.                                                           |
| [WiktApi](https://wiktapi.dev/)                                                           | Looks up word definitions through a configured WiktApi instance. WiktApi imports Wiktionary data prepared by Kaikki.org.                       |
| [Ollama](https://ollama.com/) and [OllamaSharp](https://github.com/awaescher/OllamaSharp) | Connects to a configured Ollama instance for optional features such as metadata generation and semantic search. OllamaSharp is the API client. |
