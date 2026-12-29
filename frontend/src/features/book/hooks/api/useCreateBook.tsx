import { useMutation } from "@tanstack/react-query";
import { isAxiosError } from "axios";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { BookDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";

interface CreateBookResult {
  createdBook?: BookDTO;
  // the book was not created, because it already exists
  existingBooks?: BookDTO[];
}

export const useCreateBook = () => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useMutation({
    mutationFn: async (book: BookDTO): Promise<CreateBookResult> => {
      try {
        const { data } = await clients.books.booksPost(profile?.id, book);
        return { createdBook: data };
      } catch (error) {
        if (isAxiosError(error) && error.response?.data?.existingBooks) {
          return { existingBooks: error.response.data.existingBooks };
        }

        throw error;
      }
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Creating Book",
      },
    },
  });
};
