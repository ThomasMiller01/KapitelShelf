import { type RefObject, useCallback, useEffect, useRef } from "react";

import { READING_COLUMN_GAP, readingPageWidth } from "../utils/SectionPagination";

interface SectionTurn {
  page: number;
  direction: -1 | 1;
}

interface PendingAnimation {
  target: object;
  releasePosition: number;
  outgoing?: { viewport: HTMLDivElement; scrollLeft: number; exitPosition: number };
}

interface ActiveAnimation {
  target: object;
  scrollLeft: number;
  incoming: Animation;
  outgoing?: Animation;
}

interface ReaderPageAnimation {
  overlay: RefObject<HTMLDivElement | null>;
  stop: () => void;
  prepare: (target: object, sectionTurn?: SectionTurn) => void;
  showPage: (target: object, scrollLeft: number) => void;
}

export const useReaderPageAnimation = (
  viewport: RefObject<HTMLDivElement | null>,
  columns: RefObject<HTMLDivElement | null>,
): ReaderPageAnimation => {
  const overlay = useRef<HTMLDivElement>(null);
  const pending = useRef<PendingAnimation>(null);
  const active = useRef<ActiveAnimation>(null);

  const clearAnimation = useCallback((): void => {
    const animation = active.current;
    active.current = null;
    animation?.incoming.cancel();
    animation?.outgoing?.cancel();
    overlay.current?.replaceChildren();
  }, []);

  const stop = useCallback((): void => {
    pending.current = null;
    clearAnimation();
  }, [clearAnimation]);

  useEffect(() => stop, [stop]);

  const prepare = useCallback((target: object, sectionTurn?: SectionTurn): void => {
    const frame = viewport.current;
    if (!frame || window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      return;
    }

    const releasePosition = frame.scrollLeft - (Number.parseFloat(frame.style.translate) || 0);
    let outgoing: PendingAnimation["outgoing"];
    if (sectionTurn) {
      const stride = readingPageWidth(frame) + READING_COLUMN_GAP;
      outgoing = {
        viewport: frame.cloneNode(true) as HTMLDivElement,
        scrollLeft: sectionTurn.page * stride,
        exitPosition: (sectionTurn.page + sectionTurn.direction) * stride,
      };
    }
    pending.current = { target, releasePosition, outgoing };
  }, [viewport]);

  const showPage = useCallback((target: object, scrollLeft: number): void => {
    const frame = viewport.current;
    const text = columns.current;
    if (!frame || !text) {
      return;
    }

    const release = pending.current?.target === target ? pending.current : undefined;
    if (!release && active.current?.target === target && active.current.scrollLeft === scrollLeft) {
      return;
    }

    if (release) {
      pending.current = null;
    }
    clearAnimation();
    frame.style.translate = "";
    frame.scrollTo({ left: scrollLeft, behavior: "instant" });

    if (!release) {
      return;
    }

    const outgoing = overlay.current ? release.outgoing : undefined;
    // The logical page is already in place. Translation starts it at the release position.
    const remaining = (outgoing?.exitPosition ?? scrollLeft) - release.releasePosition;
    if (Math.abs(remaining) < 1) {
      return;
    }

    const options = {
      duration: Math.max(90, Math.min(280, 280 * Math.abs(remaining) / frame.clientWidth)),
      easing: "cubic-bezier(0.2, 0.65, 0.25, 1)",
    };
    // Moving the viewport keeps its scroll range stable when a section enters from the side.
    const draggedPastSection = release.releasePosition < 0
      || release.releasePosition > frame.scrollWidth - frame.clientWidth;
    const incomingLayer = outgoing || draggedPastSection ? frame : text;
    const incoming = incomingLayer.animate(
      [{ translate: remaining + "px" }, { translate: "0px" }],
      options,
    );
    let exiting: Animation | undefined;
    if (outgoing) {
      const previous = outgoing.viewport;
      previous.inert = true;
      previous.style.translate = outgoing.scrollLeft - outgoing.exitPosition + "px";
      overlay.current?.replaceChildren(previous);
      previous.scrollTo({ left: outgoing.scrollLeft, behavior: "instant" });
      exiting = previous.animate(
        [
          { translate: outgoing.scrollLeft - release.releasePosition + "px" },
          { translate: previous.style.translate },
        ],
        options,
      );
    }
    active.current = { target, scrollLeft, incoming, outgoing: exiting };
    incoming.onfinish = (): void => {
      if (active.current?.incoming === incoming) {
        clearAnimation();
      }
    };
  }, [clearAnimation, columns, viewport]);

  return { overlay, stop, prepare, showPage };
};
