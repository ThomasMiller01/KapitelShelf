import { useDrag } from "@use-gesture/react";
import {
  type KeyboardEvent,
  type MouseEvent,
  type PointerEvent,
  useEffect,
  useRef,
} from "react";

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
  onPointerDownCapture: (event: PointerEvent<HTMLDivElement>) => void;
  onClick: (event: MouseEvent<HTMLDivElement>) => void;
  onKeyDown: (event: KeyboardEvent<HTMLDivElement>) => void;
}

const EDGE_TAP_MAX_MS = 500;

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
  const pointerPress = useRef<{ time: number; hadSelection: boolean } | null>(
    null,
  );

  const hasSelection = (): boolean => {
    const frame = viewport.current;
    const selection = frame?.ownerDocument.getSelection();
    return Boolean(
      selection &&
        !selection.isCollapsed &&
        frame?.contains(selection.anchorNode),
    );
  };

  const onPointerDownCapture = (event: PointerEvent<HTMLDivElement>): void => {
    pointerPress.current =
      event.isPrimary && event.button === 0
        ? { time: event.timeStamp, hadSelection: hasSelection() }
        : null;
  };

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
        if (pointerPress.current?.hadSelection || hasSelection()) {
          return;
        }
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
      if (last && dragStart.current !== null) {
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
    const press = pointerPress.current;
    pointerPress.current = null;
    if (event.detail > 0 && (press?.hadSelection || hasSelection())) {
      return;
    }

    const link = element?.closest<HTMLAnchorElement>("a");
    if (link?.dataset.bookLink) {
      event.preventDefault();
      openLink(link.dataset.bookLink);
    } else if (!element?.closest("button, a, input, select, textarea")) {
      if (toggleControls && event.detail > 0) {
        if (!press || event.timeStamp - press.time >= EDGE_TAP_MAX_MS) {
          return;
        }

        // The edge buttons stay keyboard-accessible while text receives pointer input.
        for (const button of event.currentTarget.querySelectorAll<HTMLButtonElement>(
          "button[data-reader-edge]:enabled",
        )) {
          const bounds = button.getBoundingClientRect();
          if (
            event.clientX >= bounds.left &&
            event.clientX < bounds.right &&
            event.clientY >= bounds.top &&
            event.clientY < bounds.bottom
          ) {
            button.click();
            return;
          }
        }
      }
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

  return { swipe, onPointerDownCapture, onClick, onKeyDown };
};
