# Book Reader

KapitelShelf includes a built-in book reader for supported local book files. Use it to read inside the app, move through chapters and pages, and adjust the reading view without leaving your library.

## What You Can Open in the Reader

Use the built-in reader for books that are stored as local KapitelShelf files.

The built-in reader currently supports these in-app formats:

- `EPUB`
- `PDF`
- `FB2`
- `TXT`

What happens with other book locations:

- Books with a local KapitelShelf file can show a **Read** button on the book detail page.
- Books stored as Kindle, Skoobe, or Onleihe links open with that provider instead of the built-in reader.
- Books marked as **Physical** or **Library** stay visible in your collection, but they cannot be opened in the built-in reader.

> ℹ️ Seeing **Read** means the book has a local file attached. The built-in reader itself currently opens only the formats listed above.

## Open a Book from Its Detail Page

1. Open the book detail page.
2. Click **Read**.
3. Start reading inside KapitelShelf.

If a local file is better handled by another app, **Download** remains available from the same book detail page.

![Book Detail Page Read Button](../.attachments/references/book-reader/BookDetailPage_ReadButton.png)

## Move Through the Book

![Book reader](../.attachments/references/book-reader/reader_view.png)

The toolbar and timeline stay visible on desktop. On mobile, tap the reading page to show or hide them. With keyboard focus on the mobile reading page, press Enter or Space to toggle them.

- On desktop, use the arrows beside the page or the left and right arrow keys to slide to the adjacent page.
- On mobile web or Android, swipe left or tap the right edge to slide forward. Swipe right or tap the left edge to slide back.
- Drag the timeline to move through the book. Its **Saved** marker shows where you opened the book. The reader uses the page count set in the book details and estimates the total from the reading layout when the field is empty.

## Table of Contents

Open the sidebar from the reader toolbar to see the book's contents. Expand a heading to see its nested entries, or choose an entry to jump there. Use **Back to Library** in the sidebar to return to the book's detail page.

![Table of Contents](../.attachments/references/book-reader/Sidebar_TableOfContents.png)

## Change Font and Appearance

Open **Settings** in the reader toolbar. The settings drawer has two tabs.

- Under **Font**, choose a font family and adjust the font size.
- Under **Appearance**, choose a light, sepia, or dark page color. On Android you can also turn on **Lock current orientation**.

KapitelShelf keeps these preferences on the same browser or Android installation.

![Reader Settings](../.attachments/references/book-reader/Reader_Settings.png)

## Translate Text or Look Up a Word

Long-press a word on a touch screen or select text on desktop to open the reader's selection dialog.

For server setup, see [Enable Translations and Dictionary Lookup](../installation.md#enable-translations-and-dictionary-lookup).

- To translate, select a word or a phrase of up to 250 characters and choose the target language. KapitelShelf remembers the dialog's target language on this browser or Android installation. If automatic source detection picks the wrong language, choose the source under **From**.
- To look up a definition, select a single word and read the results under **Dictionary**. Definitions depend on the imported Wiktionary editions and their entries.

![Dictionary and translation](../.attachments/references/book-reader/translation_dictionary_dialog.png)

## Resume Reading

KapitelShelf saves your place as you read. Open the book again under the same profile to resume at the saved passage, including on another device. The passage stays visible when the page layout changes, such as when you increase the text size or use a narrower screen.

Positions saved by an earlier reader can resume at the saved section when it can be matched. The book opens at the beginning if the saved section is unavailable.

## PDF Text Limitations

KapitelShelf displays extractable text from PDFs. Pages without extractable text are skipped. A PDF with no extractable text, such as an image-only scan, shows a message when opened.

## Related Guides

- [Book Management](./book-management.md)
- [File Handling](./file-handling.md)
- [Library and Search](./library-and-search.md)
- [Quickstart Guide](../quickstart.md)
