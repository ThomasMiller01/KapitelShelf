import { type RefObject, useEffect, useRef, useState } from "react";

const SELECTION_SETTLE_MS = 180;

interface ReaderSelection {
  translationText: string;
  closeTranslation: () => void;
  restoreSelection: () => void;
}

const readReaderSelection = (content: HTMLElement | null): Range | null => {
  const selection = content?.ownerDocument.getSelection();
  if (!content || !selection?.rangeCount || selection.isCollapsed) {
    return null;
  }

  const range = selection.getRangeAt(0);
  return content.contains(range.startContainer) && content.contains(range.endContainer)
    ? range
    : null;
};

export const useReaderSelection = (
  columns: RefObject<HTMLDivElement | null>,
  enabled: boolean,
): ReaderSelection => {
  const [translationText, setTranslationText] = useState("");
  const openedRange = useRef<Range | null>(null);

  useEffect(() => {
    const content = columns.current;
    if (!content || !enabled || translationText) {
      return;
    }

    const document = content.ownerDocument;
    let activePointer: number | undefined;
    let timer: number | undefined;

    const openAfterSelection = (): void => {
      window.clearTimeout(timer);
      if (activePointer !== undefined || !readReaderSelection(content)) {
        return;
      }
      timer = window.setTimeout(() => {
        const range = readReaderSelection(content);
        const previous = openedRange.current;
        if (
          !range ||
          (previous &&
            content.contains(previous.commonAncestorContainer) &&
            range.compareBoundaryPoints(Range.START_TO_START, previous) === 0 &&
            range.compareBoundaryPoints(Range.END_TO_END, previous) === 0)
        ) {
          return;
        }
        const text = range.toString().trim();
        if (text) {
          openedRange.current = range.cloneRange();
          setTranslationText(text);
        }
      }, SELECTION_SETTLE_MS);
    };

    const startSelection = (event: PointerEvent): void => {
      if (event.isPrimary && event.button === 0) {
        if (!readReaderSelection(content)) {
          openedRange.current = null;
        }
        activePointer = event.pointerId;
        window.clearTimeout(timer);
      }
    };

    const finishSelection = (event: PointerEvent): void => {
      if (activePointer === event.pointerId) {
        activePointer = undefined;
        openAfterSelection();
      }
    };

    // Selection changes can arrive after pointer release or a native long-press cancellation.
    document.addEventListener("selectionchange", openAfterSelection);
    content.addEventListener("pointerdown", startSelection);
    document.addEventListener("pointerup", finishSelection, true);
    document.addEventListener("pointercancel", finishSelection, true);
    return (): void => {
      window.clearTimeout(timer);
      document.removeEventListener("selectionchange", openAfterSelection);
      content.removeEventListener("pointerdown", startSelection);
      document.removeEventListener("pointerup", finishSelection, true);
      document.removeEventListener("pointercancel", finishSelection, true);
    };
  }, [columns, enabled, translationText]);

  return {
    translationText,
    closeTranslation: (): void => setTranslationText(""),
    restoreSelection: (): void => {
      const content = columns.current;
      const range = openedRange.current;
      const selection = content?.ownerDocument.getSelection();
      if (
        selection?.isCollapsed &&
        range &&
        !range.collapsed &&
        content?.contains(range.commonAncestorContainer)
      ) {
        selection.addRange(range.cloneRange());
      }
    },
  };
};
