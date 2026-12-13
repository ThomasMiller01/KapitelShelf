import { useQuery, type UseQueryResult } from "@tanstack/react-query";

import { useApi } from "../../contexts/ApiProvider";
import { MINUTE_MS } from "../../utils/TimeUtils";

export interface ReaderTranslationLanguage {
  code: string;
  name: string;
  targets: string[];
}

export const useTranslationLanguages = (): UseQueryResult<
  ReaderTranslationLanguage[]
> => {
  const { clients, basePath } = useApi();

  return useQuery({
    queryKey: ["translation-languages", basePath],
    queryFn: async ({ signal }) => {
      const { data } = await clients.translation.translationLanguagesGet({
        signal,
      });
      return data.flatMap(({ code, name, targets }) =>
        code ? [{ code, name: name ?? code, targets: targets ?? [] }] : [],
      );
    },
    staleTime: 5 * MINUTE_MS,
    retry: false,
  });
};
