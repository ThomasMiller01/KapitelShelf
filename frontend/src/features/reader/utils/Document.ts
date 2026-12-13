export interface BookLocation {
  section: number;
  offset: number;
}

export interface Chapter {
  title: string;
  section?: number;
  fragment?: string;
  children: Chapter[];
}

export interface ReadingDocument {
  sections: string[];
  chapters: Chapter[];
  language?: string;
  resolveLink?: (
    section: number,
    href: string,
  ) => { section: number; fragment?: string } | undefined;
  resolveLegacySection?: (section: number) => Promise<number | undefined>;
  dispose?: () => void;
}

interface OutlineItem {
  label?: string;
  href?: string;
  subitems?: OutlineItem[] | null;
}

export const readOutline = (
  items: OutlineItem[] | null | undefined,
  resolveSection: (path: string) => number,
  resolveFragment: (fragment: string) => string = decodeURIComponent,
): Chapter[] =>
  (items ?? []).flatMap(({ label, href, subitems }) => {
    const children = readOutline(subitems, resolveSection, resolveFragment);
    if (!label) {
      return children;
    }

    const [path, fragment] = (href ?? "").split("#", 2);
    const section = path ? resolveSection(path) : -1;
    if (section < 0 && children.length === 0) {
      return [];
    }

    return [
      {
        title: label,
        section: section < 0 ? undefined : section,
        fragment: fragment ? resolveFragment(fragment) : undefined,
        children,
      },
    ];
  });

export const resolveUnsplitSection = async (
  sections: Array<{ load(): string | Promise<string> }>,
  section: number,
): Promise<number | undefined> => {
  if (section >= sections.length) {
    return undefined;
  }

  // Older clients numbered extra sections after splitting markup at this size.
  const legacySectionLimit = 50_000;
  for (const previous of sections.slice(0, section)) {
    const previousString = await previous.load();
    const content = await fetch(previousString);
    const markup = await content.text();
    if (markup.length > legacySectionLimit) {
      return undefined;
    }
  }

  return section;
};
