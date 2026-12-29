import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useDeleteBooks = () => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (bookIdsToDelete: string[]) => {
      await clients.books.booksDelete(bookIdsToDelete);
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Deleting  books",
        showLoading: true,
        showSuccess: true,
      },
    },
    onSuccess: async () => {
      // a series is deleted with its last book, also from the watchlist
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
      await queryClient.invalidateQueries({ queryKey: ["books"] });
    },
  });
};
