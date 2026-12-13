import { useQuery, type UseQueryResult } from "@tanstack/react-query";

import { useApi } from "../../contexts/ApiProvider";
import { MINUTE_MS } from "../../utils/TimeUtils";

export const useMeaningLanguages = (): UseQueryResult<string[]> => {
  const { clients, basePath } = useApi();
  return useQuery({
    queryKey: ["meaning-languages", basePath],
    queryFn: async ({ signal }) =>
      (await clients.translation.translateMeaningLanguagesGet({ signal })).data,
    staleTime: 5 * MINUTE_MS,
    retry: false,
  });
};
