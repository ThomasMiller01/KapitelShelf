import { useMutation } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

export const useImportBookFromAsin = () => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useMutation({
    mutationFn: async (asin: string) => {
      const { data } = await clients.books.booksImportAsinPost(
        asin,
        profile?.id,
      );
      return data;
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Importing book",
      },
    },
  });
};
