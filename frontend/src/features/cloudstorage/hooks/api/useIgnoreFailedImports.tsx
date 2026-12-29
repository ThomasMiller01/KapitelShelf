import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useIgnoreFailedImports = (storageId: string) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (failedImportIds: string[]) => {
      await clients.cloudstorages.cloudstorageStoragesStorageIdFailedImportsIgnorePut(
        storageId,
        failedImportIds
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Ignoring failed imports",
        showLoading: true,
        showSuccess: true,
      },
    },
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({
          queryKey: ["cloudstorage-failed-imports", storageId],
        }),
        queryClient.invalidateQueries({
          queryKey: ["cloudstorage-by-id", storageId],
        }),
      ]);
    },
  });
};
