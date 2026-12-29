# Library Management

Manage a potentially large number of books in your library through dedicated tabs for organizing series, books, authors, categories and tags. This management interface allows you to browse, edit, delete and merge library items in bulk.

## Access the Management Interface

1. Click **Settings** in the sidebar, or at the bottom of the screen on a phone.
2. Select **Manage Library**.

By default, the page shows the items of [your library](./library-and-search.md#your-library). Use the switch at the top to manage **All books** or the library of another profile via **Others**. The number of books of an author, category or tag only counts the books in the selected view.

> ⚠️ Editing, merging and deleting always applies to all profiles, no matter which view is selected.

The Manage Library page displays tabs for each manageable item: **Series**, **Books**, **Authors**, **Categories** and **Tags**.

![Manage Library page](../.attachments/references/library-management/manage_library_page.png)

## Common Features

All management tabs share consistent functionality for browsing and organizing your library items.

### Browse and Filter Items

Each tab displays a table of items with the following features:

- **Search**: Use the search field to filter items by name or relevant properties.
- **Sort**: Click column headers to sort by that column (e.g., alphabetically, by book count, or by date).
- **Pagination**: Navigate through large collections using the pagination controls at the bottom.
- **Column Customization**: Click the **Columns** icon to show or hide specific columns.

### Edit Items Inline

For most fields, you can edit items directly in the table:

1. Double-click a cell to enter edit mode.
2. Modify the value as needed.
3. Press **Enter** to save or **Escape** to cancel.

> ℹ️ Changes are saved immediately.

### Delete Items

Select one or more items using the checkboxes on the left, then click the **Delete** button in the toolbar.

> ⚠️ Deleting items affects the libraries of all profiles:
>
> - Deleting a **book** removes the book and associated files (covers, attachments).
> - Deleting a **series** removes the series and **all books** within it.
> - Deleting an **author**, **category**, or **tag** removes only the metadata, books are not deleted. The other authors of a book are kept.

## Series Management

Manage all series in your library, view associated books and merge duplicates.

### Add or Remove Series From Your Library

1. Select one or more series using the checkboxes.
2. Click **Remove from my library** and confirm. In the other views, click **Add to my library** instead.

Removed series are not deleted. You still find them under **All books**.

### Merge Series

When you have duplicate series (e.g., "My Series" and "My series"), merge them into a single entry:

1. Select two or more series using the checkboxes.
2. Click **Merge Series** in the toolbar.

   ![Merge Series Button](../.attachments/references/library-management/merge_series_button.png)

3. Confirm the merge dialog. The first selected series becomes the target.

   ![Merge Series Confirmation](../.attachments/references/library-management/merge_series_confirmation.png)

   All books from the source series will be reassigned to the target series. The target series is added to all libraries that contained a source series.

## Books Management

Manage individual books in your library with the ability to edit metadata and delete entries.

### Edit Book Details

1. Double-click a cell to edit the field.
2. For fields with autocomplete (like **Author**), start typing to see suggestions.
3. For **Release Date**, click the "Calender" icon to open a date picker.
4. Press **Enter** to save changes.

> ℹ️ For books with several authors, the **Author** column shows the main author and the number of other authors, e.g. "Jane Doe +2". Editing the column only changes the main author. To change the other authors or their order, [edit the book](./book-management.md).

## Authors Management

Manage authors in your library, including merging duplicates when the same author is listed under different name variations.

The number of books of an author includes the books they co-wrote. Authors without any books are removed automatically.

### Merge Authors

Similarly to the series, you can also merge multiple authors, if the same author appears under different name variations (e.g., "John Smith" and "J. Smith").

To merge two authors, go to the authors tab and follow the same instructions that are detailed in the series tab.

If a book has several of the merged authors, the target author is listed only once, at the first position of the merged authors. The order of the other authors is kept.

## Categories Management

Manage categories assigned to your books, including merging duplicate category names.

### Merge Categories

Similarly to the series, you can also merge multiple categories, if you have duplicate categories (e.g., "Fiction" and "fiction").

To merge two categories, go to the categories tab and follow the same instructions that are detailed in the series tab.

## Tags Management

Manage tags assigned to your books, including merging duplicate tag names.

### Merge Tags

Similarly to the series, you can also merge multiple categories, if you have duplicate tags (e.g., "Sci-Fi" and "SciFi").

To merge two tags, go to the tags tab and follow the same instructions that are detailed in the series tab.
