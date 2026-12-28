import {
  useMutation,
  type UseMutationResult,
  useQueryClient,
} from "@tanstack/react-query";

import type { ShelvesApi } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

/**
 * Change a shelf as the current profile and reload the shown shelves.
 */
export const useShelfMutation = <T, R = unknown>(
  operation: string,
  mutationFn: (
    api: ShelvesApi,
    userId: string | undefined,
    values: T,
  ) => Promise<R>,
  showSuccess = false,
): UseMutationResult<R, Error, T> => {
  const { clients } = useApi();
  const { profile } = useUserProfile();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (values: T) =>
      mutationFn(clients.shelves, profile?.id, values),
    meta: { notify: { enabled: true, operation, showSuccess } },
    onSettled: () => {
      void queryClient.invalidateQueries({
        queryKey: ["shelves", profile?.id],
      });
    },
  });
};
