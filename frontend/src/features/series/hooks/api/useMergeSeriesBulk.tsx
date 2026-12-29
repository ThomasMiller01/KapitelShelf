import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

interface mutationFnProps {
  targetSeriesId: string;
  sourceSeriesIds: string[];
}

export const useMergeSeriesBulk = () => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({
      targetSeriesId,
      sourceSeriesIds,
    }: mutationFnProps) => {
      await clients.series.seriesSeriesIdMergePut(
        targetSeriesId,
        sourceSeriesIds,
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
    onSuccess: async () => {
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
      await queryClient.invalidateQueries({ queryKey: ["series"] });
    },
  });
};
