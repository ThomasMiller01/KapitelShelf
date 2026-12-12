import { useDrag } from "@use-gesture/react";
import { type KeyboardEvent, type MouseEvent, useEffect, useRef } from "react";

import type { ReaderPagination } from "./useReaderPagination";

type PageNavigation = Pick<
  ReaderPagination,
  | "viewport"
  | "columns"
  | "canGoBack"
  | "canGoForward"
  | "turn"
  | "settlePage"
  | "openLink"
>;

interface PageControls {
  swipe: ReturnType<typeof useDrag>;
  onClick: (event: MouseEvent<HTMLDivElement>) => void;
  onKeyDown: (event: KeyboardEvent<HTMLDivElement>) => void;
}

export const useReaderPageControls = (
  navigation: PageNavigation,
  toggleControls: () => void,
): PageControls => {
  const {
    viewport,
    columns,
    canGoBack,
    canGoForward,
    turn,
    settlePage,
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
      const text = columns.current;
      if (!frame || !text) {
        return;
      }

      if (first) {
        dragStart.current = frame.scrollLeft;
      }
      if (active && dragStart.current !== null) {
        const scale =
          frame.getBoundingClientRect().width / frame.clientWidth || 1;
        const travel = Math.max(
          canGoForward ? -frame.clientWidth : 0,
          Math.min(canGoBack ? frame.clientWidth : 0, distance / scale),
        );
        const requested = dragStart.current - travel;
        frame.scrollLeft = requested;
        text.style.translate = String(frame.scrollLeft - requested) + "px";
      }
      if (last) {
        dragStart.current = null;
        text.style.translate = "";
        const forward = (direction || distance) < 0;
        if (
          !canceled &&
          !event.type.endsWith("cancel") &&
          (direction !== 0 || Math.abs(distance) >= 60) &&
          (forward ? canGoForward : canGoBack)
        ) {
          turn(forward ? 1 : -1, true);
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
      toggleControls();
    }
  };

  const onKeyDown = (event: KeyboardEvent<HTMLDivElement>): void => {
    if (
      event.target === event.currentTarget &&
      (event.key === "Enter" || event.key === " ")
    ) {
      event.preventDefault();
      toggleControls();
    }
  };

  return { swipe, onClick, onKeyDown };
};
