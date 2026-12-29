import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useDeleteBook = (bookId: string | undefined) => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async () => {
      if (bookId === undefined) {
        return null;
      }

      await clients.books.booksBookIdDelete(bookId);
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Deleting book",
        showLoading: true,
        showSuccess: true,
      },
    },
    onSuccess: () => {
      // a series is deleted with its last book, also from the watchlist
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
    },
  });
};
