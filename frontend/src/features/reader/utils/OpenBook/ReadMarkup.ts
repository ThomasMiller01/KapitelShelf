const bookTags = new Set([
  "a",
  "abbr",
  "b",
  "blockquote",
  "br",
  "cite",
  "code",
  "dd",
  "div",
  "dl",
  "dt",
  "em",
  "figcaption",
  "figure",
  "h1",
  "h2",
  "h3",
  "h4",
  "h5",
  "h6",
  "hr",
  "i",
  "img",
  "li",
  "ol",
  "p",
  "pre",
  "s",
  "small",
  "span",
  "strong",
  "sub",
  "sup",
  "table",
  "tbody",
  "td",
  "th",
  "thead",
  "tr",
  "u",
  "ul",
]);
const discardedTags = new Set([
  "script",
  "style",
  "iframe",
  "object",
  "head",
  "template",
]);

export const readMarkup = async (
  source: Document,
  imageUrl: (path: string) => string | undefined | Promise<string | undefined>,
): Promise<string> => {
  const clean = document.createElement("div");
  const body = source.getElementsByTagNameNS("*", "body")[0];

  const copy = async (node: ChildNode): Promise<Node | undefined> => {
    if (node.nodeType === Node.TEXT_NODE) {
      return document.createTextNode(node.textContent ?? "");
    }

    if (node.nodeType !== Node.ELEMENT_NODE) {
      return undefined;
    }

    const element = node as Element;
    const tag = element.localName.toLowerCase();
    if (discardedTags.has(tag)) {
      return undefined;
    }

    if (tag === "img" || tag === "image") {
      const path =
        element.getAttribute("src") ??
        element.getAttribute("href") ??
        element.getAttributeNS("http://www.w3.org/1999/xlink", "href");
      const url = path ? await imageUrl(path) : undefined;
      if (!url) {
        return undefined;
      }

      const image = document.createElement("img");
      image.src = url;
      image.alt = element.getAttribute("alt") ?? "";
      setAnchor(image, element);
      return image;
    }

    const dest = bookTags.has(tag)
      ? document.createElement(tag)
      : document.createDocumentFragment();
    const id = element.getAttribute("id") ?? element.getAttribute("name");
    if (id) {
      if (dest instanceof HTMLElement) {
        setAnchor(dest, element);
      } else {
        const anchor = document.createElement("span");
        anchor.dataset.bookAnchor = id;
        dest.append(anchor);
      }
    }

    if (dest instanceof HTMLAnchorElement) {
      const href = element.getAttribute("href")?.trim();
      if (href && /^(https?:|mailto:)/i.test(href)) {
        dest.href = href;
        dest.target = "_blank";
        dest.rel = "noopener noreferrer";
      } else if (href && !/^(?:[\w+.-]+:|\/\/)/.test(href)) {
        dest.href = "#";
        dest.dataset.bookLink = href;
      }
    }

    await appendChildren(dest, element);
    return dest;
  };

  const appendChildren = async (
    dest: HTMLElement | DocumentFragment,
    element: Element,
  ): Promise<void> => {
    const children = await Promise.all(Array.from(element.childNodes, copy));
    for (const child of children) {
      if (child) {
        dest.append(child);
      }
    }
  };

  if (body) {
    await appendChildren(clean, body);
  }

  return clean.innerHTML;
};

const setAnchor = (dest: HTMLElement, element: Element): void => {
  const id = element.getAttribute("id") ?? element.getAttribute("name");
  if (id) {
    dest.dataset.bookAnchor = id;
  }
};

export const plainTextToMarkup = (text: string): string => {
  const content = document.createElement("div");
  content.className = "reader-plain-text";
  content.textContent = text;
  return content.outerHTML;
};
