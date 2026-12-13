import { EPUB } from "foliate-js/epub.js";
import JSZip from "jszip";

import {
  type ReadingDocument,
  readOutline,
  resolveUnsplitSection,
} from "../Document";
import { readMarkup } from "./ReadMarkup";

const imageTypes: Record<string, string> = {
  avif: "image/avif",
  gif: "image/gif",
  jpeg: "image/jpeg",
  jpg: "image/jpeg",
  png: "image/png",
  svg: "image/svg+xml",
  webp: "image/webp",
};

export const readEpub = async (file: Blob): Promise<ReadingDocument> => {
  const zip = await JSZip.loadAsync(await file.arrayBuffer());
  const epub = new EPUB({
    loadText: async (path): Promise<string> =>
      (await zip.file(path)?.async("string")) ?? "",
    loadBlob: async (path): Promise<Blob> =>
      (await zip.file(path)?.async("blob")) ?? new Blob(),
    getSize: (): number => 0,
  });

  const imageUrls = new Map<string, Promise<string>>();
  const allocatedUrls: string[] = [];

  const dispose = (): void => {
    epub.destroy();
    allocatedUrls.forEach((url) => URL.revokeObjectURL(url));
  };

  const imageUrl = (
    sectionPath: string,
    imagePath: string,
  ): Promise<string> | undefined => {
    const archive = "https://book.invalid/";
    const url = new URL(imagePath, new URL(sectionPath, archive));
    if (url.origin !== new URL(archive).origin) {
      return undefined;
    }

    const path = decodeURIComponent(url.pathname.slice(1));
    const entry = zip.file(path);
    const type =
      imageTypes[path.slice(path.lastIndexOf(".") + 1).toLowerCase()];
    if (!entry || !type) {
      return undefined;
    }

    let image = imageUrls.get(path);
    if (!image) {
      image = entry.async("arraybuffer").then((bytes) => {
        const objectUrl = URL.createObjectURL(new Blob([bytes], { type }));
        allocatedUrls.push(objectUrl);
        return objectUrl;
      });
      imageUrls.set(path, image);
    }
    return image;
  };

  try {
    const book = await epub.init();
    const sections: string[] = [];
    for (const section of book.sections) {
      const source = await section.createDocument?.();
      sections.push(
        source
          ? await readMarkup(source, (path) => imageUrl(section.id, path))
          : "",
      );
    }
    if (sections.length === 0) {
      throw new Error("This EPUB has no readable sections.");
    }

    return {
      sections,
      language: book.metadata?.language?.length === 1 ? book.metadata.language[0] : undefined,
      chapters: readOutline(
        book.toc as Parameters<typeof readOutline>[0],
        (path) =>
          book.sections.findIndex((section) => section.id === decodeURI(path)),
      ),
      resolveLink: (
        section,
        href,
      ): { section: number; fragment?: string } | undefined => {
        const archive = "https://book.invalid/";
        const url = new URL(href, new URL(book.sections[section].id, archive));
        if (url.origin !== new URL(archive).origin) {
          return undefined;
        }

        const path = decodeURIComponent(url.pathname.slice(1));
        const destination = book.sections.findIndex(
          (entry) => entry.id === path,
        );
        if (destination < 0) {
          return undefined;
        }
        return {
          section: destination,
          fragment: decodeURIComponent(url.hash.slice(1)),
        };
      },
      resolveLegacySection: (section) =>
        resolveUnsplitSection(book.sections, section),
      dispose,
    };
  } catch (error) {
    dispose();
    throw error;
  }
};
