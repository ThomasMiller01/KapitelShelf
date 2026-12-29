import { useEffect } from "react";

import { useLocalStorage } from "../../../shared/hooks/useLocalStorage";
import { useWatchlist } from "./api/useWatchlist";

const WATCHES_SERIES_KEY = "watchlist.watches-series";

/**
 * Whether the current profile has at least one series on its watchlist.
 */
export const useWatchesSeries = (): boolean => {
  const { data: watchlist } = useWatchlist();
  const [getItem, setItem] = useLocalStorage();

  const watchesSeries = watchlist ? watchlist.length > 0 : undefined;

  useEffect(() => {
    if (watchesSeries !== undefined) {
      setItem(WATCHES_SERIES_KEY, String(watchesSeries));
    }
  }, [watchesSeries, setItem]);

  // use the last known state while loading, so the navigation does not jump
  return watchesSeries ?? getItem(WATCHES_SERIES_KEY) === "true";
};
