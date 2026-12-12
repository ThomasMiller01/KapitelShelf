import {
  type RefObject,
  useCallback,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from "react";
import { useSearchParams } from "react-router-dom";

import {
  bookPageProgress,
  type PageDestination,
  type PageProgress,
} from "../utils/BookPageProgress";
import type { BookLocation, Chapter, ReadingDocument } from "../utils/Document";
import { measureSection, sectionLength } from "../utils/SectionPagination";
import { useReaderPageAnimation } from "./useReaderPageAnimation";

interface PageTarget extends BookLocation {
  fragment?: string;
  page?: number;
  estimatedPages?: number;
  save?: boolean;
}

interface MeasuredPage {
  target: PageTarget;
  page: number;
  pageCount: number;
  offset: number;
  savedPage?: number;
}

interface PaginationLayout {
  key: string;
  current?: MeasuredPage;
  measuredPages: Record<number, number>;
  unitsPerPage: number;
}

interface ReaderPaginationOptions {
  book: ReadingDocument;
  startAt: BookLocation;
  fontScale: number;
  contentFontFamily: string;
  onSave: (location: BookLocation) => void;
}

export interface ReaderPagination {
  viewport: RefObject<HTMLDivElement | null>;
  columns: RefObject<HTMLDivElement | null>;
  overlay: RefObject<HTMLDivElement | null>;
  stopPageAnimation: () => void;
  content: string;
  canGoBack: boolean;
  canGoForward: boolean;
  pageProgress: PageProgress;
  savedPage: number;
  updateLayout: () => void;
  turn: (direction: -1 | 1, animate?: boolean) => void;
  settlePage: () => void;
  openChapter: (chapter: Chapter) => void;
  openLink: (href: string) => void;
  previewPage: (destination: PageDestination) => void;
  navigateToPage: (destination: PageDestination) => void;
  returnToBookmark: () => void;
}

const DEFAULT_UNITS_PER_PAGE = 1200;

const locationFromUrl = (
  params: URLSearchParams,
  sectionCount: number,
  fallback: BookLocation,
): PageTarget => {
  const index = (name: string): number | undefined => {
    const value = params.get(name);
    if (
      value === null ||
      !/^\d+$/.test(value) ||
      !Number.isSafeInteger(Number(value))
    ) {
      return undefined;
    }
    return Number(value);
  };

  const section = index("section");
  const page = index("page");
  const offset = index("offset");

  if (section === undefined && page === undefined && offset === undefined) {
    return fallback;
  }

  return {
    section: Math.min(section ?? 0, sectionCount - 1),
    offset: offset ?? 0,
    page: offset === undefined ? page : undefined,
  };
};

export const useReaderPagination = ({
  book,
  startAt,
  fontScale,
  contentFontFamily,
  onSave,
}: ReaderPaginationOptions): ReaderPagination => {
  const [params, setParams] = useSearchParams();
  const search = params.toString();
  const knownSearch = useRef(search);
  const sectionCount = book.sections.length;
  const [target, setTarget] = useState<PageTarget>(() =>
    locationFromUrl(params, sectionCount, startAt),
  );
  const [layout, setLayout] = useState<PaginationLayout>({
    key: "",
    measuredPages: {},
    unitsPerPage: DEFAULT_UNITS_PER_PAGE,
  });
  const viewport = useRef<HTMLDivElement>(null);
  const columns = useRef<HTMLDivElement>(null);
  const resolved = useRef<{ target: PageTarget; offset: number }>(null);
  const { overlay, stop: stopPageAnimation, prepare, showPage } =
    useReaderPageAnimation(viewport, columns);
  const lengths = useMemo(
    () => book.sections.map(sectionLength),
    [book.sections],
  );

  const updateLayout = useCallback((): void => {
    const frame = viewport.current;
    const text = columns.current;
    if (!frame?.clientWidth || !frame.clientHeight || !text) {
      return;
    }

    const measurement = measureSection(frame, text);
    const key = [
      frame.clientWidth,
      frame.clientHeight,
      fontScale,
      contentFontFamily,
    ].join("/");
    const { pageCount } = measurement;
    const isNewTarget = resolved.current?.target !== target;
    if (isNewTarget) {
      let { offset } = target;
      if (target.fragment) {
        offset = measurement.anchorOffset(target.fragment);
      } else if (target.page !== undefined) {
        const requested =
          target.estimatedPages && target.estimatedPages > 1
            ? Math.round(
                (target.page * (pageCount - 1)) / (target.estimatedPages - 1),
              )
            : target.page;
        offset = measurement.startOfPage(Math.min(requested, pageCount - 1));
      }
      resolved.current = { target, offset };
    }

    const offset = resolved.current?.offset ?? 0;
    const page = measurement.pageAt(offset);
    const savedPage =
      startAt.section === target.section
        ? measurement.pageAt(startAt.offset)
        : undefined;
    // The measured text ranges share the frame's current scroll position.
    const offsetToSave =
      isNewTarget && target.save ? measurement.startOfPage(page) : undefined;
    showPage(target, page * measurement.stride);

    setLayout((previous) => {
      const { current } = previous;
      if (
        previous.key === key &&
        current?.target === target &&
        current.page === page &&
        current.pageCount === pageCount &&
        current.savedPage === savedPage
      ) {
        return previous;
      }

      const sameDimensions = previous.key === key;
      const measuredPages = sameDimensions ? previous.measuredPages : {};
      let unitsPerPage = sameDimensions
        ? previous.unitsPerPage
        : DEFAULT_UNITS_PER_PAGE;
      if (pageCount > 1) {
        unitsPerPage = Math.max(1, lengths[target.section] / pageCount);
      }

      return {
        key,
        current: { target, page, pageCount, offset, savedPage },
        measuredPages:
          measuredPages[target.section] === pageCount
            ? measuredPages
            : { ...measuredPages, [target.section]: pageCount },
        unitsPerPage,
      };
    });

    if (offsetToSave !== undefined) {
      onSave({ section: target.section, offset: offsetToSave });
    }
  }, [contentFontFamily, fontScale, lengths, onSave, showPage, startAt, target]);

  useLayoutEffect(() => {
    const frame = viewport.current;
    if (!frame) {
      return;
    }

    let active = true;
    updateLayout();
    const observer = new ResizeObserver(updateLayout);
    observer.observe(frame);
    void document.fonts.ready.then(() => {
      if (active) {
        updateLayout();
      }
    });
    return (): void => {
      active = false;
      observer.disconnect();
    };
  }, [updateLayout]);

  const { current, measuredPages, unitsPerPage } = layout;
  useEffect(() => {
    if (search !== knownSearch.current) {
      knownSearch.current = search;
      setTarget(
        locationFromUrl(new URLSearchParams(search), sectionCount, startAt),
      );
      return;
    }
    if (current?.target !== target) {
      return;
    }

    const updated = new URLSearchParams(search);
    updated.set("section", String(target.section));
    updated.delete("page");
    updated.set("offset", String(current.offset));
    if (updated.toString() !== search) {
      knownSearch.current = updated.toString();
      setParams(updated, { replace: true });
    }
  }, [current, search, sectionCount, setParams, startAt, target]);

  const page = current?.page ?? 0;
  const pageCount = current?.pageCount ?? 1;
  const canGoBack = target.section > 0 || page > 0;
  const canGoForward =
    target.section < sectionCount - 1 || page < pageCount - 1;

  const turn = useCallback(
    (direction: -1 | 1, animate = false): void => {
      if (current?.target !== target) {
        return;
      }

      const page = current.page + direction;
      if (page >= 0 && page < current.pageCount) {
        const next = { section: target.section, offset: 0, page, save: true };
        if (animate) {
          prepare(next);
        }
        setTarget(next);
        return;
      }

      const section = target.section + direction;
      if (section >= 0 && section < sectionCount) {
        const next = {
          section,
          offset: 0,
          page: direction === 1 ? 0 : Number.MAX_SAFE_INTEGER,
          save: true,
        };
        if (animate) {
          prepare(next, { page: current.page, direction });
        }
        setTarget(next);
      }
    },
    [current, prepare, sectionCount, target],
  );

  const settlePage = (): void => {
    prepare(target);
    updateLayout();
  };

  const openChapter = (chapter: Chapter): void => {
    if (chapter.section !== undefined) {
      setTarget({
        section: chapter.section,
        offset: 0,
        fragment: chapter.fragment,
        save: true,
      });
    }
  };

  const openLink = (href: string): void => {
    const destination =
      book.resolveLink?.(target.section, href) ??
      (href.startsWith("#")
        ? { section: target.section, fragment: href.slice(1) }
        : undefined);
    if (destination) {
      setTarget({ ...destination, offset: 0, save: true });
    }
  };

  const seek = (destination: PageDestination, save: boolean): void => {
    setTarget({
      section: destination.section,
      offset: 0,
      page: destination.page,
      estimatedPages: destination.pages,
      save,
    });
  };

  const pageProgress = bookPageProgress(
    lengths,
    measuredPages,
    unitsPerPage,
    target.section,
    page,
  );
  const savedPages =
    measuredPages[startAt.section] ??
    Math.max(1, Math.round(lengths[startAt.section] / unitsPerPage));
  const bookmarkPage =
    current?.savedPage ??
    Math.floor(
      (startAt.offset * savedPages) / Math.max(1, lengths[startAt.section]),
    );

  return {
    viewport,
    columns,
    overlay,
    stopPageAnimation,
    content: book.sections[target.section],
    canGoBack,
    canGoForward,
    pageProgress,
    savedPage: pageProgress.getAbsolutePage(startAt.section, bookmarkPage),
    updateLayout,
    turn,
    settlePage,
    openChapter,
    openLink,
    previewPage: (destination) => seek(destination, false),
    navigateToPage: (destination) => seek(destination, true),
    returnToBookmark: () => setTarget({ ...startAt, save: true }),
  };
};
