# Book Reader Rewrite Plan

**Status** · Agreed for implementation.

## Scope

Build a new reader from the moment a user selects **Read** in the library through closing the book and resuming it later. The library hands the reader a book to open. The new reader owns loading, rendering, navigation, appearance, and reading progress.

Design and implement the reader from scratch. Use the everyday workflows in this plan as the first release's feature list. Review the existing app contracts at integration to connect library entry, book file access, and saved progress.

Ship the complete replacement with EPUB, FB2, TXT, and text-based PDF support on desktop web, mobile web, and Android.

## Reading experience

- **One paginated reading mode.** Previous and Next move one screen at a time and continue across section boundaries. Desktop users can turn pages with the visible buttons or the left and right arrow keys. Mobile web and Android users can use the buttons or swipe.
- **Chapter navigation.** Show the current chapter name when available. When the book supplies a table of contents, let readers jump directly to its destinations.
- **Appearance.** Follow the app's light or dark theme. Remember one text-size preference per browser or Android installation and apply it to every book opened there.
- **Resume automatically.** Open a new book at the beginning. On refresh or reopen, restore the last saved passage for the same profile, including when opening the book on a different device.

## Document and layout

Each file loader produces ordered sections and an optional table of contents. All four loaders feed the same reading view, which lays out and paginates the content for the current viewport and text size.

| Format | Required content |
| --- | --- |
| EPUB and FB2 | Preserve paragraphs, headings, lists, and inline images. Use the book's chapter destinations when provided. |
| TXT | Display plain text and preserve line breaks. |
| PDF | Display extractable text in the shared reading view. Show a clear message when the file has no extractable text. |

## Reading progress

Store one location per book and profile. Save the content location at the start of the visible page as the user navigates, including page turns and chapter jumps. Resolve that location to the page containing it when restoring progress or laying out the book again after a text-size or viewport change.

Keep the storage contract focused on loading and saving a single location. Check the existing API at integration time and reuse it if it fits. If the contract needs to change, build the backend, regenerate Swagger and the TypeScript client, and verify that the frontend builds.

Carry over existing progress at least to the saved section where the section can be matched reliably. Save a position in the new format when the user next navigates.

## Build order

1. **Build the new EPUB flow end to end.** Use an ordinary EPUB with images and a table of contents to exercise loading, pagination, page turns, chapter jumps, appearance, and reopening at the saved passage after closing the book.
2. **Connect profile progress.** Verify saved positions across devices and cover opening a book with an existing saved section.
3. **Add FB2, TXT, and PDF.** Use each loader with the shared reading view. Verify the supported content and navigation for each format.
4. **Replace the reader.** Run the release checks on desktop web, mobile web, and Android. Switch the library's **Read** action to the new reader, remove the superseded reader code, and update the [Book Reader guide](references/book-reader.md).

## Release checks

- [ ] An ordinary book in each supported format opens and can be read through section boundaries. A PDF with no extractable text shows a clear message.
- [ ] Desktop buttons and arrow keys work. Buttons and swipes turn pages in both directions on mobile web and Android, including at section boundaries.
- [ ] The table of contents lands at the supplied destinations. The current chapter is visible when available.
- [ ] The reader follows the app theme and remembers text size for other books on the same device. Changing text size or screen width keeps the current passage visible.
- [ ] Refreshing, reopening, or switching devices under the same profile restores the last saved passage. An existing saved position opens at the saved section where it can be matched.
