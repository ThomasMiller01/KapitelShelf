import { useMutation } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useBookSearchSuggestions = (libraryUserId: string | undefined) => {
  const { clients } = useApi();

  return useMutation({
    mutationFn: async (term: string) => {
      if (term === "") {
        return [];
      }

      const { data } = await clients.books.booksSearchSuggestionsGet(
        term,
        libraryUserId,
      );
      return data;
    },
  });
};
