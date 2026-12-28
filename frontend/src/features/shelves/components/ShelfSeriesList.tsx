import {
  closestCenter,
  DndContext,
  type DragEndEvent,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import {
  rectSortingStrategy,
  SortableContext,
  sortableKeyboardCoordinates,
  useSortable,
} from "@dnd-kit/sortable";
import { CSS } from "@dnd-kit/utilities";
import CloseIcon from "@mui/icons-material/Close";
import { Box, Button, Grid, Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";
import InfiniteScroll from "react-infinite-scroll-component";
import { Link } from "react-router-dom";

import type { SeriesDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { NoItemsFoundCard } from "../../../shared/components/base/feedback/NoItemsFoundCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import SeriesCard from "../../series/components/SeriesCard";
import { useMoveShelfSeries } from "../hooks/api/useMoveShelfSeries";
import { useShelfMutation } from "../hooks/api/useShelfMutation";
import { useShelfSeriesList } from "../hooks/api/useShelfSeriesList";

interface ShelfSeriesListProps {
  shelfId: string;
  // drag series to reorder them, or remove them
  organize: boolean;
}

export const ShelfSeriesList = ({
  shelfId,
  organize,
}: ShelfSeriesListProps): ReactElement => {
  const { data, fetchNextPage, hasNextPage, isLoading, isError, refetch } =
    useShelfSeriesList(shelfId);
  const { mutate: moveSeries } = useMoveShelfSeries(shelfId);
  const { mutate: removeSeries } = useShelfMutation(
    "Removing series from shelf",
    (api, userId, seriesId: string) =>
      api.shelvesShelfIdSeriesSeriesIdDelete(shelfId, seriesId, userId),
  );

  const sensors = useSensors(
    useSensor(MouseSensor, { activationConstraint: { distance: 5 } }),
    // press and hold, so that the page can still be scrolled
    useSensor(TouchSensor, {
      activationConstraint: { delay: 200, tolerance: 5 },
    }),
    useSensor(KeyboardSensor, {
      coordinateGetter: sortableKeyboardCoordinates,
    }),
  );

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Series" showRandomFacts />;
  }

  if (isError && data === undefined) {
    return <RequestErrorCard useImage itemName="series" onRetry={refetch} />;
  }

  const series = data?.pages.flatMap((p) => p.items ?? []) ?? [];

  if (series.length === 0) {
    return (
      <Stack alignItems="center" px={2} textAlign="center">
        <NoItemsFoundCard useImage itemName="Series on this shelf" extraSmall />
        <Typography color="text.secondary" mb={2}>
          Open a series in your library and select "Add to shelf".
        </Typography>
        <Button component={Link} to="/library" variant="outlined">
          Go to library
        </Button>
      </Stack>
    );
  }

  const ids = series.map((x) => x.id ?? "");

  const onDragEnd = ({ active, over }: DragEndEvent): void => {
    if (over === null || active.id === over.id) {
      return;
    }

    const seriesId = String(active.id);
    moveSeries({
      seriesId,
      from: ids.indexOf(seriesId),
      to: ids.indexOf(String(over.id)),
    });
  };

  return (
    <InfiniteScroll
      dataLength={series.length}
      next={fetchNextPage}
      hasMore={hasNextPage}
      loader={<LoadingCard itemName="more" />}
      style={{ padding: "24px", overflow: "visible" }}
    >
      <DndContext
        sensors={sensors}
        collisionDetection={closestCenter}
        onDragEnd={onDragEnd}
      >
        <SortableContext items={ids} strategy={rectSortingStrategy}>
          <Grid container spacing={2}>
            {series.map((x) => (
              <Grid key={x.id}>
                {organize ? (
                  <SortableSeriesCard
                    series={x}
                    onRemove={() => removeSeries(x.id ?? "")}
                  />
                ) : (
                  <SeriesCard series={x} />
                )}
              </Grid>
            ))}
          </Grid>
        </SortableContext>
      </DndContext>
    </InfiniteScroll>
  );
};

interface SortableSeriesCardProps {
  series: SeriesDTO;
  onRemove: () => void;
}

const SortableSeriesCard = ({
  series,
  onRemove,
}: SortableSeriesCardProps): ReactElement => {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: series.id ?? "" });

  return (
    <Box
      ref={setNodeRef}
      style={{ transform: CSS.Translate.toString(transform), transition }}
      sx={{ position: "relative", height: "100%", zIndex: isDragging ? 1 : 0 }}
    >
      <Box
        {...attributes}
        {...listeners}
        aria-label={`Move ${series.name}`}
        sx={{
          height: "100%",
          cursor: isDragging ? "grabbing" : "grab",
          userSelect: "none",
          WebkitTouchCallout: "none",
          touchAction: "manipulation",
          // don't drag the image instead of the card
          "& img": { pointerEvents: "none" },
        }}
      >
        <SeriesCard series={series} linkEnabled={false} />
      </Box>
      <Box position="absolute" top={4} right={4}>
        <IconButtonWithTooltip
          tooltip="Remove from shelf"
          aria-label={`Remove ${series.name} from shelf`}
          size="small"
          onClick={onRemove}
          sx={{
            bgcolor: "background.paper",
            "&:hover": { bgcolor: "background.default" },
          }}
        >
          <CloseIcon fontSize="small" />
        </IconButtonWithTooltip>
      </Box>
    </Box>
  );
};
