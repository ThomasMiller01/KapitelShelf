import { type UseQueryResult, useQuery } from "@tanstack/react-query";

import { useApi } from "../../../shared/contexts/ApiProvider";

export const SETUP_REQUIRED_KEY = ["setup-required"];

export const useSetupRequired = (): UseQueryResult<boolean> => {
  const { clients } = useApi();

  return useQuery({
    queryKey: SETUP_REQUIRED_KEY,
    queryFn: async () => {
      const { data } = await clients.setup.setupGet();
      return data;
    },
  });
};
