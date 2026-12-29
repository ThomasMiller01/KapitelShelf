import { useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { SortingModel } from "../../../../shared/hooks/useItemsTableParams";
import {
  ToCategoriesSortByDTO,
  ToSortDirectionDTO,
} from "../../../../shared/utils/SortingUtils";
import { MINUTE_MS } from "../../../../shared/utils/TimeUtils";

const DEFAULT_PAGE_SIZE = 24;

interface useCategoriesListQueryProps {
  page: number;
  pageSize?: number;
  sorting?: SortingModel;
  filter?: string | null;
  // undefined shows all books
  libraryUserId?: string;
}

export const useCategoriesListQuery = ({
  page,
  pageSize = DEFAULT_PAGE_SIZE,
  sorting,
  filter,
  libraryUserId,
}: useCategoriesListQueryProps) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ["categories", page, pageSize, sorting, filter, libraryUserId],
    queryFn: async () => {
      const sortBy = ToCategoriesSortByDTO(sorting?.field);
      const sortDir = ToSortDirectionDTO(sorting?.sort);

      const { data } = await clients.categories.categoriesGet(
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
