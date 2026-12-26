import { type UseQueryResult, useQuery } from "@tanstack/react-query";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const ACCOUNTS_KEY = ["accounts"];

export const useAccountsList = (): UseQueryResult<AccountDTO[]> => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ACCOUNTS_KEY,
    queryFn: async () => {
      const { data } = await clients.accounts.accountsGet();
      return data;
    },
    refetchOnMount: "always",
  });
};
