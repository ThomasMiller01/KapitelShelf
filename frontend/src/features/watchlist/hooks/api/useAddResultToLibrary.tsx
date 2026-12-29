import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { BookDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";

export const useAddResultToLibrary = () => {
  const { profile } = useUserProfile();
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (book: BookDTO) => {
      if (book.id === undefined) {
        return;
      }

      const { data, status } =
        await clients.watchlist.watchlistResultResultIdLibraryPut(
          book.id,
          profile?.id,
        );

      // new books return 201 (Created)
      return { book: data, alreadyExisted: status === 200 };
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Adding book to library",
        showSuccess: true,
        showLoading: true,
      },
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["watchlist", profile?.id] });
    },
  });
};
