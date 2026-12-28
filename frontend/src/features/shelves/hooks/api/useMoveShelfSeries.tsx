import { arrayMove } from "@dnd-kit/sortable";
import {
  type InfiniteData,
  useMutation,
  useQueryClient,
} from "@tanstack/react-query";

import type { SeriesDTOPagedResult } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { ShelfSeriesKey } from "./useShelfSeriesList";

interface MoveSeriesValues {
  seriesId: string;
  from: number;
  to: number;
}

export const useMoveShelfSeries = (shelfId: string) => {
  const { clients } = useApi();
  const { profile } = useUserProfile();
  const queryClient = useQueryClient();
  const queryKey = ShelfSeriesKey(profile?.id, shelfId);

  return useMutation({
    mutationFn: ({ seriesId, to }: MoveSeriesValues) =>
      clients.shelves.shelvesShelfIdSeriesSeriesIdPositionPut(
        shelfId,
        seriesId,
        profile?.id,
        to,
      ),
    // save the moves in the order they were made
    scope: { id: `move-shelf-series-${shelfId}` },
    meta: {
      notify: {
        enabled: true,
        operation: "Changing the order",
        showLoading: false,
      },
    },
    // show the new order right away
    onMutate: async ({ from, to }) => {
      await queryClient.cancelQueries({ queryKey });
      queryClient.setQueryData<InfiniteData<SeriesDTOPagedResult>>(
        queryKey,
        (data) => {
          if (data === undefined) {
            return data;
          }

          const series = arrayMove(
            data.pages.flatMap((page) => page.items ?? []),
            from,
            to,
          );
          return {
            ...data,
            pages: data.pages.map((page) => ({
              ...page,
              items: series.splice(0, page.items?.length ?? 0),
            })),
          };
        },
      );
    },
    onSettled: () => {
      void queryClient.invalidateQueries({
        queryKey: ["shelves", profile?.id],
      });
    },
  });
};
