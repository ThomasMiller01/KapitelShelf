import { useInfiniteQuery } from "@tanstack/react-query";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

const PAGE_SIZE = 24;

export const ShelfSeriesKey = (
  userId: string | undefined,
  shelfId: string,
): (string | undefined)[] => ["shelves", userId, "series", shelfId];

export const useShelfSeriesList = (shelfId: string) => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useInfiniteQuery({
    queryKey: ShelfSeriesKey(profile?.id, shelfId),
    queryFn: async ({ pageParam }) => {
      const { data } = await clients.shelves.shelvesShelfIdSeriesGet(
        shelfId,
        profile?.id,
        pageParam,
        PAGE_SIZE,
      );
      return data;
    },
    initialPageParam: 1,
    getNextPageParam: (lastPage, pages) => {
      const total = lastPage.totalCount ?? 0;
      const loaded = pages.flatMap((p) => p.items).length;
      return loaded < total ? pages.length + 1 : undefined;
    },
  });
};
