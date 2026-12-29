# Book Management

KapitelShelf supports manual entry, file imports, metadata enrichment and removal workflows so you can maintain an organised library.

The series of a new book is added to the [library](./library-and-search.md#your-library) of your current profile.

## Add a Book Manually

1. Click the **`+`** button on the top right.

   ![Create Dialog](../.attachments/references/book-management/manual/create_dialog.png)

2. Select **Create Book**.

   ![Create Book Button](../.attachments/references/book-management/manual/create_book.png)

3. Fill out the book details such as title and description.
4. _Optional:_ Import metadata as described in [Import Metadata for a Book](./metadata.md#import-metadata-for-a-book).
5. Click **Create Book** to save the entry.

If a book with this title already exists, KapitelShelf shows it. You can add the series of the existing book to your library, or go back to the form and change the title.

## Import from a File

1. Click the **`+`** button on the top right.
2. Choose **Import Book**.

   ![Import Book Button](../.attachments/references/book-management/import/import_book.png)

3. Drag and drop your book files into the dotted area or click the area to select files manually.
4. After a successful import, click **View** in the notification to open the new book.

   ![Successful Import](../.attachments/references/book-management/import/successful_import.png)

> If an imported book includes a local file, the book detail page can show **Read**. For supported in-app formats, reader settings, and reading limitations, see [Book Reader](./book-reader.md).

## Import a Book That Already Exists

KapitelShelf stores every book only once. If you import a book that already exists, for example because another profile imported it, the series of the existing book is added to your library and a message names the book. This applies to files, CSV files, ASINs and [watchlist](./watchlist.md) results.

- A book already exists if it has the same title or location, or contains the same file.
- The existing book is not changed. Only if it has no file yet, the imported file is added to it.
- If the authors differ, nothing is imported and you see an error. The same applies if several existing books match.

> ⚠️ If no author is known, the title alone decides. Check the book named in the message, as it could be another book with the same title.

## Bulk Import from CSV

KapitelShelf can ingest a full library from a CSV file, creating a book for each row.

1. Open the **Import Book** dialog as described above.
2. Select your prepared `.csv` file.
3. KapitelShelf processes each row and creates the matching books.
4. A summary shows how many books were created or already existed, and any errors. The titles are listed in your [notifications](./notifications.md).

> ℹ️ Rows missing required properties (e.g. the Title) are skipped.

### Required Format

Use the following column structure for successful imports:

| Title\*  | Description | Author   | ReleaseDate | SeriesName | SeriesNumber | Pages | Tags                | Categories          | LocationType | LocationValue |
| -------- | ----------- | -------- | ----------- | ---------- | ------------ | ----- | ------------------- | ------------------- | ------------ | ------------- |
| `string` | `string`    | `string` | `string`    | `string`   | `int`        | `int` | `string,string,...` | `string,string,...` | `enum`       | `string`      |

- **Title**: `string` (required)
- **Description**: `string`
- **Author**: `string` (first name and last name separated by a space, or `Doe, Jane`). Separate several authors with semicolons, e.g. `Jane Doe;John Smith`. The first one is the main author.
- **ReleaseDate**: `string` (UTC format `YYYY-mm-ddTHH:MM:ss.fffZ`)
- **SeriesName**: `string`
- **SeriesNumber**: `int` (>= 0)
- **Pages**: `int` (>= 0)
- **Tags**: `string` (comma-separated list)
- **Categories**: `string` (comma-separated list)
- **LocationType**: `string` (`Physical`, `KapitelShelf`, `Kindle`, `Skoobe`, `Onleihe`, `Library`)
- **LocationValue**: `string` (set only if the chosen LocationType requires a value)

### Example Rows

| Title      | Description    | Author              | ReleaseDate              | SeriesName | SeriesNumber | Pages | Tags                | Categories                    | LocationType | LocationValue                          |
| ---------- | -------------- | ------------------- | ------------------------ | ---------- | ------------ | ----- | ------------------- | ----------------------------- | ------------ | -------------------------------------- |
| My Title   | My Description | Jane Doe;John Smith | 2023-04-23T15:20:17.357Z | My Series  | 1            | 100   | Tag1,Tag2           | Category1,Category2           | Skoobe       | https://www.skoobe.de/books/mybook     |
| My Title 2 | My Description | Jane                | 2023-04-23T15:20:17.357Z | My Series  | 1            | 100   | My Special Tag,Tag2 | My Special Category,Category2 | Kindle       | https://www.amazon.de/mybook/dp/bookid |

## Import from ASIN

> Learn more about ASINs at [amazon.com](https://sell.amazon.com/blog/what-is-an-asin).

1. Click the **`+`** button on the top right.
2. Choose **Import Book**.
3. Select **Import from ASIN**.

   ![Import from ASIN button](../.attachments/references/book-management/import/import_from_asin_button.png)

4. Enter the ASIN in the provided field.
5. Click **Import Book** to fetch the metadata.

   ![Import from ASIN page](../.attachments/references/book-management/import/import_from_asin_page.png)

## Edit a Book

Open the book detail page and select the **Edit** (pencil) icon.

![Edit Button](../.attachments/references/book-management/edit/edit_button.png)

Update the necessary fields and confirm with **Edit Book**.

### Use AI to generate tags and categories

> ℹ️ **Requires AI** to be **configured** in KapitelShelf. See [AI Quickstart](../ai.md) for more information.

You can use AI to generate tags and categories when editing a book.

Click the "Generate Tags & Categories" button, which will add the generated tags and categories.

![AI generate Tags & Categories](../.attachments/references/book-management/edit/ai_generate_tags_category_button.png)

## Delete a Book

Deleting a book deletes it for everyone. To only remove its series from your own library, see [Your Library](./library-and-search.md#your-library).

> ℹ️ Deleting a **book** also removes associated files such as covers or attachments.
>
> ⚠️ Deleting a **series** removes the series and **all books** inside it.

On the book detail page, click the **Delete** (trash) icon.

![Delete Button](../.attachments/references/book-management/delete/delete_button.png)

The dialog shows which other profiles have the series of the book in their library. Confirm the action via the red **Delete** button.

![Delete Dialog](../.attachments/references/book-management/delete/delete_dialog.png)

## Book Rating

Every user profile has its own ratings. On a book detail page you can:

- **Add new rating**: Use the star icon to select a value, the rating is saved to your active profile.
- **Edit existing rating**: Click the edit icon to update your rating.
- **Delete existing rating**: Use the remove action in the rating options menu to remove your rating from your profile.

Calculated averages for the book (and for series) are computed from all user ratings and displayed alongside your personal value.

For more information about book ratings, see [Book Rating](./book-ratings.md).

![Book Rating](../.attachments/references/book-management/book-rating.png)
