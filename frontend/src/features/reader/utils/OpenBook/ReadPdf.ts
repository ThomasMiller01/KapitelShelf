import workerUrl from "../../../../../node_modules/foliate-js/vendor/pdfjs/pdf.worker.mjs?url";
import type { Chapter, ReadingDocument } from "../Document";
import { plainTextToMarkup } from "./ReadMarkup";

interface PdfOutline {
  title: string;
  dest: string | unknown[] | null;
  items: PdfOutline[];
}

interface PdfDocument {
  numPages: number;
  getPage(number: number): Promise<{
    getTextContent(): Promise<{
      items: Array<{ str: string; hasEOL: boolean } | object>;
    }>;
  }>;
  getOutline(): Promise<PdfOutline[] | null>;
  getDestination(name: string): Promise<unknown[] | null>;
  getPageIndex(reference: unknown): Promise<number>;
}

interface PdfJs {
  GlobalWorkerOptions: { workerSrc: string };
  getDocument(source: { data: ArrayBuffer }): {
    promise: Promise<PdfDocument>;
    destroy(): Promise<void>;
  };
}

export const readPdf = async (file: Blob): Promise<ReadingDocument> => {
  // @ts-expect-error The vendored PDF.js module has no declaration file.
  await import("../../../../../node_modules/foliate-js/vendor/pdfjs/pdf.mjs");
  const { pdfjsLib } = globalThis as typeof globalThis & { pdfjsLib: PdfJs };
  pdfjsLib.GlobalWorkerOptions.workerSrc = workerUrl;
  const loading = pdfjsLib.getDocument({ data: await file.arrayBuffer() });

  try {
    const pdf = await loading.promise;
    const sections: string[] = [];
    const printedPages: number[] = [];
    let unsplitPrefix = 0;
    for (let index = 0; index < pdf.numPages; index++) {
      const page = await pdf.getPage(index + 1);
      const { items } = await page.getTextContent();
      const text = items
        .map((item) =>
          "str" in item ? item.str + (item.hasEOL ? "\n" : "") : "",
        )
        .join("")
        .trim();
      if (text) {
        printedPages.push(index);
        if (
          unsplitPrefix === sections.length &&
          text.length * 6 + items.length * 20 < 50_000
        ) {
          unsplitPrefix++;
        }
        sections.push(plainTextToMarkup(text));
      }
    }
    if (sections.length === 0) {
      throw new Error("This PDF has no extractable text.");
    }

    const readChapters = async (items: PdfOutline[]): Promise<Chapter[]> => {
      const chapters: Chapter[] = [];
      for (const { title, dest, items: children } of items) {
        const destination =
          typeof dest === "string" ? await pdf.getDestination(dest) : dest;
        let section: number | undefined;
        if (destination) {
          const [reference] = destination;
          const page =
            typeof reference === "number"
              ? reference
              : await pdf.getPageIndex(reference);
          const index = printedPages.findIndex((printed) => printed >= page);
          if (index >= 0) {
            section = index;
          }
        }
        chapters.push({
          title,
          section,
          children: await readChapters(children),
        });
      }
      return chapters;
    };
    const chapters = await readChapters((await pdf.getOutline()) ?? []);
    return {
      sections,
      chapters,
      resolveLegacySection: (section): Promise<number | undefined> =>
        Promise.resolve(
          section < sections.length && section <= unsplitPrefix
            ? section
            : undefined,
        ),
    };
  } finally {
    await loading.destroy();
  }
};
