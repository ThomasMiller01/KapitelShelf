import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

export const useAddSeriesToWatchlist = (
  seriesId: string | undefined,
  onSuccess = () => {}
) => {
  const { clients } = useApi();
  const { profile } = useUserProfile();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async () => {
      if (seriesId === undefined || profile?.id === undefined) {
        return null;
      }

      await clients.watchlist.watchlistSeriesSeriesIdWatchPut(
        seriesId,
        profile.id
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Adding series to watchlist",
        showLoading: false,
        showSuccess: false,
      },
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: ["series-is-on-watchlist", seriesId],
      });
      void queryClient.invalidateQueries({ queryKey: ["watchlist", profile?.id] });
      onSuccess?.();
    },
  });
};
