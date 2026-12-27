import { useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

export const useStorageById = (storageId: string | undefined) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ["cloudstorage-by-id", storageId],
    queryFn: async () => {
      if (storageId === undefined) {
        return null;
      }

      const { data } =
        await clients.cloudstorages.cloudstorageStoragesStorageIdGet(storageId);
      return data;
    },
    // downloads, scans and retries run in the background
    refetchInterval: 5000,
  });
};
