import { useMutation, useQueryClient } from "@tanstack/react-query";
import type { DuplicateHandlingDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useNotification } from "../../../../shared/hooks/useNotification";

interface RetryFailedImportsProps {
  failedImportIds: string[];
  // what to do when a book already exists with another file
  duplicateHandling?: DuplicateHandlingDTO;
}

export const useRetryFailedImports = (storageId: string) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();
  const { triggerNavigate } = useNotification();

  return useMutation({
    mutationFn: async ({
      failedImportIds,
      duplicateHandling,
    }: RetryFailedImportsProps) => {
      await clients.cloudstorages.cloudstorageStoragesStorageIdFailedImportsRetryPut(
        storageId,
        duplicateHandling,
        failedImportIds
      );
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Importing files again",
        showLoading: true,
      },
    },
    onSuccess: async (_, { failedImportIds }) => {
      triggerNavigate({
        operation: "Started Import",
        itemName: `${failedImportIds.length} file${
          failedImportIds.length !== 1 ? "s" : ""
        }`,
        url: "/settings/tasks",
      });

      // ignored files are listed again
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
