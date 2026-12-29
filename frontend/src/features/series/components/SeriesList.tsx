import { Grid } from "@mui/material";
import type { ReactElement } from "react";
import InfiniteScroll from "react-infinite-scroll-component";
import { useNavigate } from "react-router-dom";

import type { SeriesDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { NoItemsFoundCard } from "../../../shared/components/base/feedback/NoItemsFoundCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { EmptyLibrary } from "../../library/components/EmptyLibrary";
import { useLibraryView } from "../../library/hooks/useLibraryView";
import { useSeriesList } from "../hooks/api/useSeriesList";
import SeriesCard from "./SeriesCard";

const SeriesList = (): ReactElement => {
  const navigate = useNavigate();

  const { libraryUserId } = useLibraryView();

  const { data, fetchNextPage, hasNextPage, isLoading, isError, refetch } =
    useSeriesList(libraryUserId);

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Series" showRandomFacts />;
  }

  if (isError) {
    return <RequestErrorCard useImage itemName="series" onRetry={refetch} />;
  }

  if (data?.pages[0].totalCount === 0) {
    if (libraryUserId !== undefined) {
      return <EmptyLibrary />;
    }

    return (
      <NoItemsFoundCard
        itemName="Series"
        useImage
        onCreate={() => navigate("/library/books/create")}
      />
    );
  }

  return (
    <InfiniteScroll
      dataLength={data?.pages.flatMap((p) => p.items).length ?? 0}
      next={fetchNextPage}
      hasMore={hasNextPage}
      loader={<LoadingCard itemName="more" />}
      style={{ padding: "24px" }}
    >
      <Grid container spacing={2}>
        {data?.pages
          .flatMap((p) => p.items)
          .filter((series): series is SeriesDTO => Boolean(series))
          .map((series) => (
            <Grid key={series.id}>
              <SeriesCard series={series} />
            </Grid>
          ))}
      </Grid>
    </InfiniteScroll>
  );
};

export default SeriesList;
