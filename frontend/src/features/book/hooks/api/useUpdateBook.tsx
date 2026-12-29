import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { BookDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";

export const useUpdateBook = () => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (book: BookDTO) => {
      if (book.id === undefined) {
        return null;
      }

      await clients.books.booksBookIdPut(book.id, book);
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Updating book",
        showLoading: true,
        showSuccess: true,
      },
    },
    onSuccess: async () => {
      // a series is deleted when its last book moves to another one, also from the watchlist
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
      await queryClient.invalidateQueries({ queryKey: ["books"] });
    },
  });
};
