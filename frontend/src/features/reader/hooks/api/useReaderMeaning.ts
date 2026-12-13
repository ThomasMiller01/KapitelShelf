import { useQuery, type UseQueryResult } from "@tanstack/react-query";

import type {
  MeaningRequest,
  WordMeaning,
} from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useReaderMeaning = ({
  word,
  language,
}: MeaningRequest): UseQueryResult<WordMeaning[]> => {
  const { clients, basePath } = useApi();
  return useQuery({
    queryKey: ["reader-meaning", basePath, word, language],
    queryFn: async ({ signal }) =>
      (
        await clients.translation.translateMeaningPost(
          { word, language },
          { signal },
        )
      ).data,
    enabled: Boolean(word && language),
    gcTime: 0,
    retry: false,
    refetchOnWindowFocus: false,
  });
};
