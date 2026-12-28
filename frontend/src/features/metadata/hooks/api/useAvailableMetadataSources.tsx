import type { UseQueryResult } from "@tanstack/react-query";
import { useQuery } from "@tanstack/react-query";

import type { MetadataSources } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useAvailableMetadataSources = (
  enabled: boolean
): UseQueryResult<MetadataSources[]> => {
  const { clients } = useApi();
  return useQuery({
    enabled,
    queryKey: ["metadata-sources"],
    queryFn: async () => {
      const { data } = await clients.metadata.metadataSourcesGet();
      return data;
    },
  });
};
