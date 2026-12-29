import { useMutation, useQueryClient } from "@tanstack/react-query";

import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useSetStorageProfiles = (storageId: string) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (userIds: string[]) => {
      await clients.cloudstorages.cloudstorageStoragesStorageIdProfilesPut(
        storageId,
        userIds,
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Changing libraries",
        showSuccess: true,
      },
    },
    onSuccess: () =>
      queryClient.invalidateQueries({
        queryKey: ["cloudstorage-by-id", storageId],
      }),
  });
};
