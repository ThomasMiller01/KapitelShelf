import { useMutation, useQueryClient } from "@tanstack/react-query";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

interface UpdateLibrarySeries {
  seriesIds: string[];
  inLibrary: boolean;
}

/**
 * Add series to the library of the current profile or remove them.
 */
export const useUpdateLibrarySeries = () => {
  const { clients } = useApi();
  const { profile } = useUserProfile();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({ seriesIds, inLibrary }: UpdateLibrarySeries) => {
      const userId = profile?.id;
      if (userId === undefined) {
        return;
      }

      await Promise.all(
        seriesIds.map((seriesId) =>
          inLibrary
            ? clients.series.seriesSeriesIdLibraryUserIdPut(seriesId, userId)
            : clients.series.seriesSeriesIdLibraryUserIdDelete(seriesId, userId),
        ),
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Updating your library",
        showSuccess: true,
      },
    },
    // some series may have been updated, even if another one failed
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: ["series-by-id"] }),
        queryClient.invalidateQueries({ queryKey: ["series"] }),
        queryClient.invalidateQueries({ queryKey: ["book-by-id"] }),
      ]),
  });
};
