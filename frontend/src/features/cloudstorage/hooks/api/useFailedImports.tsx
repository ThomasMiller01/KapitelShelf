import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";

interface useFailedImportsProps {
  storageId: string;
  page: number;
  pageSize: number;
  ignored: boolean;
  filter?: string;
}

export const useFailedImports = ({
  storageId,
  page,
  pageSize,
  ignored,
  filter,
}: useFailedImportsProps) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: [
      "cloudstorage-failed-imports",
      storageId,
      page,
      pageSize,
      ignored,
      filter,
    ],
    queryFn: async () => {
      const { data } =
        await clients.cloudstorages.cloudstorageStoragesStorageIdFailedImportsGet(
          storageId,
          page,
          pageSize,
          ignored,
          filter
        );
      return data;
    },
    placeholderData: keepPreviousData,
    // scans and retries run in the background
    refetchInterval: 5000,
  });
};
