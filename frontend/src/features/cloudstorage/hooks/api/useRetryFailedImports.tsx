import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useNotification } from "../../../../shared/hooks/useNotification";

export const useRetryFailedImports = (storageId: string) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();
  const { triggerNavigate } = useNotification();

  return useMutation({
    mutationFn: async (failedImportIds: string[]) => {
      await clients.cloudstorages.cloudstorageStoragesStorageIdFailedImportsRetryPut(
        storageId,
        failedImportIds
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Retrying failed imports",
        showLoading: true,
      },
    },
    onSuccess: async (_, failedImportIds) => {
      triggerNavigate({
        operation: "Started Import Retry",
        itemName: `${failedImportIds.length} file${failedImportIds.length !== 1 ? "s" : ""}`,
        url: "/settings/tasks",
      });

      // ignored files are listed again
      await queryClient.invalidateQueries({
        queryKey: ["cloudstorage-failed-imports", storageId],
      });
      await queryClient.invalidateQueries({
        queryKey: ["cloudstorage-by-id", storageId],
      });
    },
  });
};
