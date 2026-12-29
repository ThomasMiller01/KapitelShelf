export const ImageTypes = ["image/png", "image/jpeg", "image/webp"];

export const BookFileTypes = [
  "application/epub+zip", // .epub
  "application/pdf", // .pdf
  ".fb2", // .fb2
  "application/x-fictionbook+xml", // .fb2
  "application/x-fictionbook", // .fb2
  "text/plain", // .txt
  "text/html", // .htm, .html
  "application/xhtml+xml", // .xhtml
  "application/msword", // .doc
  "application/vnd.openxmlformats-officedocument.wordprocessingml.document", // .docx
  "application/vnd.oasis.opendocument.text", // .odt
  "application/rtf", // .rtf
  "text/csv", // .csv
];

// Shown to the user, keep in sync with BookFileTypes.
export const BookFileTypeNames = [
  "epub",
  "pdf",
  "fb2",
  "txt",
  "html/xhtml",
  "doc/docx",
  "odt",
  "rtf",
  "csv",
];

// Android filters by MIME type and does not know .fb2, so it ignores the extension.
// Only offer unknown files in the file picker, as they also match files that are no books.
export const BookFilePickerTypes = [
  ...BookFileTypes,
  "application/octet-stream", // unknown file types
];
