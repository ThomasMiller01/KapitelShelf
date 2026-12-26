import {
  type UseMutationResult,
  useMutation,
  useQueryClient,
} from "@tanstack/react-query";

import { ACCOUNT_KEY } from "../../../../shared/contexts/AuthProvider";
import { ACCOUNTS_KEY } from "./useAccountsList";

/**
 * Change an account and reload the shown accounts. The dialogs show the errors themselves.
 */
export const useAccountMutation = <T,>(
  operation: string,
  mutationFn: (values: T) => Promise<unknown>,
  onSuccess: () => void
): UseMutationResult<unknown, Error, T> => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn,
    meta: {
      notify: {
        enabled: true,
        operation,
        showError: false,
        showSuccess: true,
      },
    },
    onSuccess,
    // also after an error, because only a part of the changes could be saved
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: ACCOUNTS_KEY }),
        queryClient.invalidateQueries({ queryKey: ACCOUNT_KEY }),
      ]),
  });
};
