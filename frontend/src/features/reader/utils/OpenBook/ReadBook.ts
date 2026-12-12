import type { ReadingDocument } from "../Document";
import { readEpub } from "./ReadEpub";
import { readFb2 } from "./ReadFb2";
import { readPdf } from "./ReadPdf";

export const openBook = async (
  file: Blob,
  extension: string,
): Promise<ReadingDocument> => {
  switch (extension) {
    case "epub":
      return readEpub(file);

    case "fb2":
      return readFb2(file);

    case "pdf":
      return readPdf(file);

    case "txt": {
      const content = await file.text();
      return { sections: [content], chapters: [] };
    }

    default:
      throw new Error("This book file format is unsupported.");
  }
};
