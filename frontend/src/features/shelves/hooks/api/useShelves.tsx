import { useQuery } from "@tanstack/react-query";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

/**
 * Get the own and shared shelves, optionally only those a series is on.
 */
export const useShelves = (seriesId?: string) => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useQuery({
    queryKey: ["shelves", profile?.id, "list", seriesId],
    queryFn: async () => {
      const { data } = await clients.shelves.shelvesGet(profile?.id, seriesId);
      return data;
    },
    enabled: profile?.id !== undefined,
  });
};
