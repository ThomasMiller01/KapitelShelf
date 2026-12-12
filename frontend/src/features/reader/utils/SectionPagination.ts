export const READING_COLUMN_GAP = 15;

// The layout width keeps fractional pixels and is independent of visual scaling.
export const readingPageWidth = (viewport: HTMLElement): number =>
  Number.parseFloat(getComputedStyle(viewport).width);

interface ContentPart {
  node: Node;
  start: number;
}

interface SectionLayout {
  pageCount: number;
  stride: number;
  pageAt(offset: number): number;
  startOfPage(page: number): number;
  anchorOffset(fragment: string): number;
}

export const measureSection = (viewport: HTMLElement, columns: HTMLElement): SectionLayout => {
  const width = readingPageWidth(viewport);
  const stride = width + READING_COLUMN_GAP;
  const pageCount = Math.max(1, Math.round((columns.scrollWidth - width) / stride) + 1);
  const { parts, length } = contentParts(columns);
  const { left: origin, width: displayWidth } = columns.getBoundingClientRect();
  const scale = displayWidth / width || 1;
  const range = document.createRange();
  const pageAt = (offset: number): number => {
    if (parts.length === 0 || offset === 0) { return 0; }
    const point = Math.min(offset, length - 1);

    let low = 0;
    let high = parts.length - 1;
    while (low < high) {
      const middle = Math.ceil((low + high) / 2);
      if (parts[middle].start <= point) {low = middle;}
      else {high = middle - 1;}
    }
    const { node, start } = parts[low];
    if (node instanceof Text) {
      range.setStart(node, point - start);
      range.setEnd(node, point - start + 1);
    } else {
      range.selectNode(node);
    }
    const rect = range.getClientRects()[0];
    const column = rect ? Math.floor(((rect.left - origin) / scale + 1) / stride) : 0;
    return Math.max(0, Math.min(column, pageCount - 1));
  };

  const startOfPage = (page: number): number => {
    let low = 0;
    let high = Math.max(0, length - 1);
    while (low < high) {
      const middle = Math.floor((low + high) / 2);
      if (pageAt(middle) < page) {low = middle + 1;}
      else {high = middle;}
    }
    return low;
  };

  const anchorOffset = (fragment: string): number => {
    const anchor = Array.from(columns.querySelectorAll<HTMLElement>("[data-book-anchor]"))
      .find((element) => element.dataset.bookAnchor === fragment);
    if (!anchor) { return 0; }

    const part = parts.find(({ node }) =>
      anchor.contains(node) || Boolean(anchor.compareDocumentPosition(node) & Node.DOCUMENT_POSITION_FOLLOWING));
    return part?.start ?? Math.max(0, length - 1);
  };

  return { pageCount, stride, pageAt, startOfPage, anchorOffset };
};

const contentParts = (columns: Node): { parts: ContentPart[]; length: number } => {
  const parts: ContentPart[] = [];
  let length = 0;
  const walker = document.createTreeWalker(columns, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT);
  let node: Node | null;
  while ((node = walker.nextNode())) {
    if (node instanceof Text && node.data.trim()) {
      parts.push({ node, start: length });
      length += node.length;
    } else if (node instanceof HTMLImageElement) {
      parts.push({ node, start: length });
      length++;
    }
  }

  return { parts, length };
};

export const sectionLength = (html: string): number => {
  const section = document.createElement("template");
  section.innerHTML = html;
  return contentParts(section.content).length;
};
