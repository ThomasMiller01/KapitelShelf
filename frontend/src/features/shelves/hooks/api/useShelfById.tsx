import { useQuery } from "@tanstack/react-query";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

export const useShelfById = (shelfId: string) => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useQuery({
    queryKey: ["shelves", profile?.id, "detail", shelfId],
    queryFn: async () => {
      const { data } = await clients.shelves.shelvesShelfIdGet(
        shelfId,
        profile?.id,
      );
      return data;
    },
  });
};
