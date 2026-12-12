import { makeFB2 } from "foliate-js/fb2.js";

import { type ReadingDocument, readOutline, resolveUnsplitSection } from "../Document";
import { readMarkup } from "./ReadMarkup";

export const readFb2 = async (file: Blob): Promise<ReadingDocument> => {
  const book = await makeFB2(file);
  const dispose = (): void => book.destroy();

  try {
    const sections: string[] = [];
    for (const section of book.sections) {
      const source = section.createDocument?.();
      source?.querySelectorAll("[data-foliate-id]").forEach((heading) => {
        heading.setAttribute("id", "fb2-toc-" + heading.getAttribute("data-foliate-id"));
      });
      sections.push(source ? await readMarkup(source, (url) =>
        url.startsWith("blob:") ? url : undefined) : "");
    }
    if (sections.length === 0) {throw new Error("This FB2 has no readable sections.");}

    return {
      sections,
      chapters: readOutline(book.toc, (path) =>
        book.sections.findIndex((section) => String(section.id) === path), (fragment) => "fb2-toc-" + fragment),
      resolveLink: (_section, href): { section: number; fragment?: string } | undefined => {
        const result = book.resolveHref(href);
        if (result.index === undefined || result.index < 0) { return undefined; }
        return { section: result.index, fragment: href.split("#", 2)[1] };
      },
      resolveLegacySection: (section) => resolveUnsplitSection(book.sections, section),
      dispose,
    };
  } catch (error) {
    dispose();
    throw error;
  }
};
