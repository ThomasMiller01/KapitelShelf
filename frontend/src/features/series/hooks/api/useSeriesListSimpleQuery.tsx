import { useQuery } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { SortingModel } from "../../../../shared/hooks/useItemsTableParams";
import {
  ToSeriesSortByDTO,
  ToSortDirectionDTO,
} from "../../../../shared/utils/SortingUtils";
import { MINUTE_MS } from "../../../../shared/utils/TimeUtils";

const DEFAULT_PAGE_SIZE = 24;

interface useSeriesListSimpleQueryProps {
  page: number;
  pageSize?: number;
  sorting?: SortingModel;
  filter?: string | null;
  // undefined shows all books
  libraryUserId?: string;
}

export const useSeriesListSimpleQuery = ({
  page,
  pageSize = DEFAULT_PAGE_SIZE,
  sorting,
  filter,
  libraryUserId,
}: useSeriesListSimpleQueryProps) => {
  const { clients } = useApi();

  return useQuery({
    queryKey: ["series", page, pageSize, sorting, filter, libraryUserId],
    queryFn: async () => {
      const sortBy = ToSeriesSortByDTO(sorting?.field);
      const sortDir = ToSortDirectionDTO(sorting?.sort);

      const { data } = await clients.series.seriesGet(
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
