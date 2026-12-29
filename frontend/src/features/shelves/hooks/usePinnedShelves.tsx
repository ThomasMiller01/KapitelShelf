import { useCallback, useContext, useMemo } from "react";

import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { UserSettingsContext } from "../../../shared/contexts/UserSettingsContext";
import { useShelves } from "./api/useShelves";

const PINNED_KEY = "shelves.pinned";

interface PinnedShelvesResult {
  pinnedShelves: ShelfDTO[];
  isPinned: (shelfId: string | undefined) => boolean;
  togglePin: (shelfId: string) => void;
  isLoaded: boolean;
}

/**
 * The shelves the current profile pinned, in the order they were pinned.
 */
export const usePinnedShelves = (): PinnedShelvesResult => {
  // useSetting has its own state per component, but pins are shown in several places at once
  const settings = useContext(UserSettingsContext);
  if (!settings) {
    throw new Error("usePinnedShelves must be used in UserSettingsProvider");
  }

  const { getSetting, setSetting, isLoaded } = settings;
  const { data: shelves } = useShelves();

  const pinnedIds = useMemo(() => {
    const value = getSetting(PINNED_KEY);
    return Array.isArray(value) ? value.map(String) : [];
  }, [getSetting]);

  // skips shelves that were deleted or are no longer shared
  const pinnedShelves = useMemo(
    () =>
      pinnedIds
        .map((id) => shelves?.find((x) => x.id === id))
        .filter((x) => x !== undefined),
    [pinnedIds, shelves],
  );

  const isPinned = useCallback(
    (shelfId: string | undefined): boolean =>
      shelfId !== undefined && pinnedIds.includes(shelfId),
    [pinnedIds],
  );

  const togglePin = useCallback(
    (shelfId: string): void =>
      setSetting(
        PINNED_KEY,
        pinnedIds.includes(shelfId)
          ? pinnedIds.filter((id) => id !== shelfId)
          : [...pinnedIds, shelfId],
      ),
    [pinnedIds, setSetting],
  );

  return { pinnedShelves, isPinned, togglePin, isLoaded };
};
