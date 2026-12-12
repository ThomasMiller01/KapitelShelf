import { useDrag } from "@use-gesture/react";
import { type KeyboardEvent, type MouseEvent, useEffect, useRef } from "react";

import { readingPageWidth } from "../utils/SectionPagination";
import type { ReaderPagination } from "./useReaderPagination";

type PageNavigation = Pick<
  ReaderPagination,
  | "viewport"
  | "canGoBack"
  | "canGoForward"
  | "turn"
  | "settlePage"
  | "stopPageAnimation"
  | "openLink"
>;

interface PageControls {
  swipe: ReturnType<typeof useDrag>;
  onClick: (event: MouseEvent<HTMLDivElement>) => void;
  onKeyDown: (event: KeyboardEvent<HTMLDivElement>) => void;
}

export const useReaderPageControls = (
  navigation: PageNavigation,
  toggleControls?: () => void,
): PageControls => {
  const {
    viewport,
    canGoBack,
    canGoForward,
    turn,
    settlePage,
    stopPageAnimation,
    openLink,
  } = navigation;
  const dragStart = useRef<number | null>(null);

  useEffect(() => {
    const keyDown = (event: globalThis.KeyboardEvent): void => {
      if (
        event.defaultPrevented ||
        event.altKey ||
        event.ctrlKey ||
        event.metaKey ||
        event.shiftKey ||
        event
          .composedPath()
          .some(
            (node) =>
              node instanceof Element &&
              node.matches(
                "a,button,input,select,textarea,[contenteditable],[role=slider]",
              ),
          )
      ) {
        return;
      }

      if (event.key === "ArrowLeft" || event.key === "ArrowRight") {
        event.preventDefault();
        turn(event.key === "ArrowLeft" ? -1 : 1);
      }
    };

    window.addEventListener("keydown", keyDown);
    return (): void => window.removeEventListener("keydown", keyDown);
  }, [turn]);

  const swipe = useDrag(
    ({
      active,
      first,
      last,
      canceled,
      event,
      movement: [distance],
      swipe: [direction],
    }) => {
      const frame = viewport.current;
      if (!frame) {
        return;
      }

      if (first) {
        stopPageAnimation();
        dragStart.current = frame.scrollLeft;
      }
      if (active && dragStart.current !== null) {
        const width = readingPageWidth(frame);
        const scale = frame.getBoundingClientRect().width / width || 1;
        const travel = Math.max(
          canGoForward ? -width : 0,
          Math.min(canGoBack ? width : 0, distance / scale),
        );
        const requested = dragStart.current - travel;
        frame.scrollLeft = requested;
        frame.style.translate = String(frame.scrollLeft - requested) + "px";
      }
      if (last) {
        dragStart.current = null;
        const forward = (direction || distance) < 0;
        if (
          !canceled &&
          !event.type.endsWith("cancel") &&
          (direction !== 0 || Math.abs(distance) >= 60) &&
          (forward ? canGoForward : canGoBack)
        ) {
          turn(forward ? 1 : -1);
        } else {
          settlePage();
        }
      }
    },
    { axis: "x", filterTaps: true, pointer: { keys: false } },
  );

  const onClick = (event: MouseEvent<HTMLDivElement>): void => {
    const element = event.target instanceof Element ? event.target : null;
    const link = element?.closest<HTMLAnchorElement>("a");
    if (link?.dataset.bookLink) {
      event.preventDefault();
      openLink(link.dataset.bookLink);
    } else if (!element?.closest("button, a, input, select, textarea")) {
      toggleControls?.();
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>): void => {
    if (
      toggleControls &&
      event.target === event.currentTarget &&
      (event.key === "Enter" || event.key === " ")
    ) {
      event.preventDefault();
      toggleControls();
    }
  };

  return { swipe, onClick, onKeyDown };
};
