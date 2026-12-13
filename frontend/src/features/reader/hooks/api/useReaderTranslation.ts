import { useQuery, type UseQueryResult } from "@tanstack/react-query";

import type {
  TranslationRequest,
  TranslationResult,
} from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useReaderTranslation = (
  { text, source, target }: TranslationRequest,
  enabled: boolean,
): UseQueryResult<TranslationResult> => {
  const { clients, basePath } = useApi();

  return useQuery({
    queryKey: ["reader-translation", basePath, text, source, target],
    queryFn: async ({ signal }) =>
      (
        await clients.translation.translationPost(
          { text, source, target },
          { signal },
        )
      ).data,
    enabled,
    gcTime: 0,
    retry: false,
    refetchOnWindowFocus: false,
  });
};
