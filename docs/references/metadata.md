# Metadata

Enrich your books with data from external sources directly within KapitelShelf.

## Import Metadata for a Book

1. Click **Import Metadata** at the bottom of the page when you create or edit a book.

   ![Import metadata button](../.attachments/references/metadata/import/import_metadata_button.png)

KapitelShelf searches all available sources using the book title as the lookup key.

![Import metadata dialog](../.attachments/references/metadata/import/import_metadata_dialog.png)

2. Select the desired entry to overwrite the current metadata with the displayed values.

## Set Up Google Books

Google only answers searches that include an API key. Until an [administrator](./accounts.md#roles) adds one, **Google** is disabled in the import metadata dialog.

1. Open the [Google Cloud Console](https://console.cloud.google.com/projectcreate), sign in, and create a project.
2. Open the [Books API](https://console.cloud.google.com/apis/library/books.googleapis.com) and click **Enable**.
3. Go to [Credentials](https://console.cloud.google.com/apis/credentials) and click **Create credentials** > **API key**.
4. Under **API restrictions**, restrict the key to the **Books API**. Do not restrict it to websites, because the KapitelShelf server uses the key.
5. In KapitelShelf, open **Settings** > **General** and paste the key into **Metadata** > **Google Books API Key**. It is saved automatically.

> ℹ️ Creating a key is free. Google limits how many searches you can make per day.

## Filter Metadata Sources

Toggle metadata sources directly within the dialog to include or exclude them from the search.

![Metadata sources](../.attachments/references/metadata/import/import_metadata_sources.png)
