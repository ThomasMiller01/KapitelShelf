import { type UseQueryResult, useQuery } from "@tanstack/react-query";

import type { ExternalProviderDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../shared/contexts/ApiProvider";

export const useLoginProviders = (): UseQueryResult<ExternalProviderDTO[]> => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ["login-providers"],
    queryFn: async () => {
      const { data } = await clients.auth.authProvidersGet();
      return data;
    },
  });
};
