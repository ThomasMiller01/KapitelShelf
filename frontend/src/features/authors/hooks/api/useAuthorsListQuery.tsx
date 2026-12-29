import { useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { SortingModel } from "../../../../shared/hooks/useItemsTableParams";
import {
  ToAuthorsSortByDTO,
  ToSortDirectionDTO,
} from "../../../../shared/utils/SortingUtils";
import { MINUTE_MS } from "../../../../shared/utils/TimeUtils";

const DEFAULT_PAGE_SIZE = 24;

interface useAuthorsListQueryProps {
  page: number;
  pageSize?: number;
  sorting?: SortingModel;
  filter?: string | null;
  // undefined shows all books
  libraryUserId?: string;
}

export const useAuthorsListQuery = ({
  page,
  pageSize = DEFAULT_PAGE_SIZE,
  sorting,
  filter,
  libraryUserId,
}: useAuthorsListQueryProps) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ["authors", page, pageSize, sorting, filter, libraryUserId],
    queryFn: async () => {
      const sortBy = ToAuthorsSortByDTO(sorting?.field);
      const sortDir = ToSortDirectionDTO(sorting?.sort);

      const { data } = await clients.authors.authorsGet(
        page,
        pageSize,
        sortBy,
        sortDir,
        filter ?? undefined,
        libraryUserId,
      );
      return data;
    },
    placeholderData: (previousData) => previousData,
    staleTime: 5 * MINUTE_MS,
    refetchOnMount: "always",
  });
};
