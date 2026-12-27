import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

interface useFailedImportsProps {
  storageId: string;
  page: number;
  pageSize: number;
  ignored: boolean;
}

export const useFailedImports = ({
  storageId,
  page,
  pageSize,
  ignored,
}: useFailedImportsProps) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: [
      "cloudstorage-failed-imports",
      storageId,
      page,
      pageSize,
      ignored,
    ],
    queryFn: async () => {
      const { data } =
        await clients.cloudstorages.cloudstorageStoragesStorageIdFailedImportsGet(
          storageId,
          page,
          pageSize,
          ignored
        );
      return data;
    },
    placeholderData: keepPreviousData,
    // scans and retries run in the background
    refetchInterval: 5000,
  });
};
