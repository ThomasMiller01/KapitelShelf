import { type RefObject, useEffect, useState } from "react";

const SELECTION_SETTLE_MS = 180;

interface ReaderSelection {
  translationText: string;
  closeTranslation: () => void;
}

const readReaderSelection = (content: HTMLElement | null): string => {
  const selection = content?.ownerDocument.getSelection();
  if (!content || !selection?.rangeCount || selection.isCollapsed) {
    return "";
  }

  const range = selection.getRangeAt(0);
  return content.contains(range.startContainer) && content.contains(range.endContainer)
    ? selection.toString().trim()
    : "";
};

export const useReaderSelection = (
  columns: RefObject<HTMLDivElement | null>,
  enabled: boolean,
): ReaderSelection => {
  const [translationText, setTranslationText] = useState("");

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
        const text = readReaderSelection(content);
        if (text) {
          setTranslationText(text);
        }
      }, SELECTION_SETTLE_MS);
    };

    const startSelection = (event: PointerEvent): void => {
      if (event.isPrimary && event.button === 0) {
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
    closeTranslation: (): void => {
      const selection = columns.current?.ownerDocument.getSelection();
      if (readReaderSelection(columns.current)) {
        selection?.removeAllRanges();
      }
      setTranslationText("");
    },
  };
};
