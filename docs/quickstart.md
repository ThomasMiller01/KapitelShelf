# Quickstart Guide

Welcome to KapitelShelf! This guide walks you through the first essential actions so you can start organising your library within minutes. If you have not set up the application yet, begin with the [Installation Guide](./installation.md) before continuing.

## 1. Create the First Administrator Account

Before you can start using KapitelShelf, you first have to create an administratoir account. To do this, you need a setup code.

Keep your setup code private. Anyone who has it can create the first administrator account. Find it using the method for your installation.

| Installation      | Where to find the setup code                                                                                                                                                                                                         |
| ----------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Helm              | In your Kubernetes dashboard, open **Secrets** in the deployment namespace. Reveal the decoded **code** field of **kapitelshelf-setup**. If you changed the chart name, look for the Secret ending in `-setup`.                      |
| Docker Compose    | Use the value you configured for `KapitelShelf__SetupCode`. If you did not set one, open `admin-setup-code.txt` in the API data directory, usually named `<project>_kapitelshelf_data`, using a volume browser.                      |
| Standalone Docker | Use the value you configured for `KapitelShelf__SetupCode`. If you did not set one, open `admin-setup-code.txt` in the API data directory. With the installation guide's example, this is `./data/admin-setup-code.txt` on the host. |

Once the setup screen is available, the intended flow is as follows.

```mermaid
flowchart TD
    Code["Find your private setup code"] --> Open["Open KapitelShelf frontend"]
    Open --> Form["Enter the code and choose a username and password"]
    Form --> Create["Create administrator"]
```

Choose a unique password of at least 15 characters. Once the administrator is created, the setup code can no longer be used. If you lose the code before setup, configure a new private code and restart the api. For Helm, update the setup Secret and restart the API pods.

## 2. Launch the Frontend

Open your browser and navigate to your KapitelShelf instance.

```text
http://localhost:5173
```

> ℹ️ The exact URL depends on how KapitelShelf was installed. <br /> **docker-compose** or **Docker** deployments typically use the address above. <br /> **Helm** deployments should use the URL configured via the `frontend.ingress` value.

## 3. Create the Administrator Account

TODO: will be done in a later PBI

## 4. Create Your First User Profile

A user profile stores personalised settings, ratings and reading metadata. Create one to begin using KapitelShelf.

1. Click the **`+` (plus)** button to open the new profile dialog.

   ![Create User Profile Button](./.attachments/references/user-profiles/create_user_profile_button.png)

2. Enter a username and press **Save**.

   ![Create User Profile Dialog](./.attachments/references/user-profiles/create_user_profile_dialog.png)

## 5. Add a Book to Your Library

Start curating your collection by adding a title manually.

1. Click the **`+`** button in the top-right corner.

   ![Create Dialog](./.attachments/references/book-management/manual/create_dialog.png)

2. Choose **Create Book**.

   ![Create Book Button](./.attachments/references/book-management/manual/create_book.png)

3. Fill in the book details such as title and description.
4. _Optional:_ Import richer metadata using the workflow described in [Import Metadata for a Book](./references.md#import-metadata-for-a-book).
5. Click **Create Book** at the bottom-right to save it.

Your new book immediately appears in your personal library.

## 6. Explore Your Library

Browse the collection you have built and dive into each series.

1. Select **Library** from the navigation to see every series you own.

   ![Visit Library](./.attachments/references/library-and-search/library/visit_library.png)

> ℹ️ Series act as containers for books. To focus on a single series, open it from the list and explore the options described in [Library and Search](./references.md#library-and-search).

## 7. Open a Book in the Built-In Reader

If a book detail page shows **Read**, you can launch the built-in reader from there.

1. Open the book detail page.
2. Click **Read** to launch the built-in reader.

KapitelShelf remembers your reading position for the active user profile and resumes from that saved spot the next time you open the same book.

For supported formats, navigation, personalization options and reader limitations, see [Book Reader](./references/book-reader.md).

![Book Detail Page Read Button](./.attachments/references/book-reader/BookDetailPage_ReadButton.png)

## 8. Start with AI

If you want to use KapitelShelf's AI features _(search, metadata generation)_, see the full guide: [AI Quickstart in KapitelShelf](./ai.md).

## Next Steps

- Continue building your collection: import files, upload CSVs or fetch books by ASIN. The [References](./references.md) page covers each method in depth.
- Review the [FAQ](./faq.md) if you have questions about common scenarios.
- Join the community via the [GitHub discussions](https://github.com/ThomasMiller01/KapitelShelf/discussions/categories/general) or report bugs through the [issue tracker](https://github.com/ThomasMiller01/KapitelShelf/issues).

Enjoy organising your reading life with KapitelShelf! 🎉
