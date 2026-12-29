import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useMergeSeries = (seriesId: string | undefined) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (targetSeriesId: string | undefined) => {
      if (seriesId === undefined || targetSeriesId === undefined) {
        return null;
      }

      await clients.series.seriesSeriesIdMergeTargetSeriesIdPut(
        seriesId,
        targetSeriesId
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Merging series",
        showLoading: true,
        showSuccess: true,
      },
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
    },
  });
};
