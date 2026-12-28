# Quickstart Guide

Welcome to KapitelShelf! This guide walks you through the first essential actions so you can start organising your library within minutes. If you have not set up the application yet, begin with the [Installation Guide](./installation.md) before continuing.

## 1. Launch the Frontend

Open your browser and navigate to your KapitelShelf instance.

```text
http://localhost:5173
```

> ℹ️ The address depends on your installation. With **Docker**, it is the one above unless you [changed it](./installation.md#set-your-addresses). With **Helm**, it is the domain in your values file.

## 2. Create the First Administrator Account

KapitelShelf needs one administrator before anyone can log in. To make sure that only you can create it, KapitelShelf asks for a one-time **setup code**.

First, get your setup code:

**Docker Compose**: run this in the folder of your `docker-compose.yaml`:

```bash
docker compose exec api cat /var/lib/kapitelshelf/data/admin-setup-code.txt
```

**Helm**: run this, or open the Secret `kapitelshelf-setup` in your Kubernetes dashboard:

```bash
kubectl get secret kapitelshelf-setup --namespace kapitelshelf -o go-template='{{.data.code | base64decode}}'
```

**Docker (Standalone)**: open the file `admin-setup-code.txt` in the data folder you chose, for example `./data`.

> ℹ️ Did you choose your own code with `KapitelShelf__SetupCode`? Then use that one.

> ⚠️ Keep the code private. Anyone who has it can create the administrator before you do.

When you open KapitelShelf for the first time, it shows the setup page.

![Setup page](./.attachments/references/accounts/setup_page.png)

1. Enter your **setup code**, a **username**, and a **password** of at least 15 characters.
2. Repeat the password and click **Create administrator**.

You are now logged in as administrator. The setup code can no longer be used.

> ℹ️ Is the code not accepted? Set your own with [`KapitelShelf__SetupCode`](./installation.md#all-settings) and start the API again. With Helm, change it in the Secret and restart the API.

To give other people access, see [Accounts and Login](./references/accounts.md).

## 3. Create Your First User Profile

A user profile stores your personal settings, ratings, and reading progress. Create one to begin using KapitelShelf.

1. Click the **`+` (plus)** button to open the new profile dialog.

   ![Create User Profile Button](./.attachments/references/user-profiles/create_user_profile_button.png)

2. Enter a username and press **Save**.

   ![Create User Profile Dialog](./.attachments/references/user-profiles/create_user_profile_dialog.png)

## 4. Add a Book to Your Library

Start curating your collection by adding a title manually.

1. Click the **`+`** button in the top-right corner.

   ![Create Dialog](./.attachments/references/book-management/manual/create_dialog.png)

2. Choose **Create Book**.

   ![Create Book Button](./.attachments/references/book-management/manual/create_book.png)

3. Fill in the book details such as title and description.
4. _Optional:_ Import richer metadata using the workflow described in [Import Metadata for a Book](./references/metadata.md#import-metadata-for-a-book).
5. Click **Create Book** at the bottom-right to save it.

Your new book immediately appears in your personal library.

## 5. Explore Your Library

Browse the collection you have built and dive into each series.

1. Select **Library** from the navigation to see every series you own.

   ![Visit Library](./.attachments/references/library-and-search/library/visit_library.png)

> ℹ️ Series act as containers for books. To focus on a single series, open it from the list and explore the options described in [Library and Search](./references/library-and-search.md).

## 6. Open a Book in the Built-In Reader

If a book detail page shows **Read**, you can launch the built-in reader from there.

1. Open the book detail page.
2. Click **Read** to launch the built-in reader.

KapitelShelf remembers your reading position for the active user profile and resumes from that saved spot the next time you open the same book.

For supported formats, navigation, personalization options and reader limitations, see [Book Reader](./references/book-reader.md).

![Book Detail Page Read Button](./.attachments/references/book-reader/BookDetailPage_ReadButton.png)

## 7. Start with AI

If you want to use KapitelShelf's AI features _(search, metadata generation)_, see the full guide: [AI Quickstart in KapitelShelf](./ai.md).

## Next Steps

- Continue building your collection: import files, upload CSVs or fetch books by ASIN. The [References](./references.md) page covers each method in depth.
- Turn on [Optional Features](./optional-features.md), such as translations, cloud storage, or Google Books metadata.
- Review the [FAQ](./faq.md) if you have questions about common scenarios.
- Join the community via the [GitHub discussions](https://github.com/ThomasMiller01/KapitelShelf/discussions/categories/general) or report bugs through the [issue tracker](https://github.com/ThomasMiller01/KapitelShelf/issues).

Enjoy organising your reading life with KapitelShelf! 🎉
