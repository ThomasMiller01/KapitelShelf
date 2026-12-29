import AddLinkIcon from "@mui/icons-material/AddLink";
import LibraryAddIcon from "@mui/icons-material/LibraryAdd";
import RemoveCircleOutlineIcon from "@mui/icons-material/RemoveCircleOutline";
import { Rating } from "@mui/material";
import { GridColDef } from "@mui/x-data-grid";
import { useState } from "react";
import { SeriesDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import {
  LinkColumn,
  ManageItemsTable,
} from "../../../shared/components/ManageItemsTable";
import { useItemsTableParams } from "../../../shared/hooks/useItemsTableParams";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import {
  MY_LIBRARY,
  RemoveFromLibraryDialog,
  useLibraryView,
  useUpdateLibrarySeries,
} from "../../library";
import { useDeleteSeriesBulk } from "../hooks/api/useDeleteSeriesBulk";
import { useMergeSeriesBulk } from "../hooks/api/useMergeSeriesBulk";
import { useSeriesListSimpleQuery } from "../hooks/api/useSeriesListSimpleQuery";
import { useUpdateSeries } from "../hooks/api/useUpdateSeries";
import { normalizeSeries } from "../utils/SeriesUtils";

export const columns: GridColDef<SeriesDTO>[] = [
  {
    field: "name",
    headerName: "Series",
    flex: 1,
    minWidth: 220,
    sortable: true,
    editable: true,
    valueGetter: (_, row) => row.name ?? "-",
  },
  {
    field: "rating",
    headerName: "Rating",
    type: "number",
    width: 120,
    sortable: true,
    align: "right",
    headerAlign: "right",
    valueGetter: (_, row) => row.rating ?? row.calculatedRating,
    renderCell: (params) => {
      if (params.value == null) {
        return null;
      }

      return (
        <Rating
          value={params.value / 2}
          max={5}
          precision={0.5}
          readOnly
          size="small"
        />
      );
    },
  },
  {
    field: "totalBooks",
    headerName: "Books",
    type: "number",
    width: 120,
    sortable: true,
    align: "right",
    headerAlign: "right",
    valueGetter: (_, row) => row.totalBooks ?? 0,
  },
  {
    field: "updatedAt",
    headerName: "Updated",
    width: 180,
    sortable: true,
    valueGetter: (_, row) => FormatTime(row.updatedAt),
  },
  {
    field: "createdAt",
    headerName: "Created",
    width: 120,
    sortable: true,
    valueGetter: (_, row) => FormatTime(row.createdAt, "date"),
  },
  LinkColumn((params) => `/library/series/${params.row.id}`),
];

export const ManageSeriesList = () => {
  const { page, pageSize, sorting, filter, setItemsTableParams } =
    useItemsTableParams({
      defaultPageSize: 15,
    });
  const { view, libraryUserId } = useLibraryView();

  const { data, isLoading, isError, refetch } = useSeriesListSimpleQuery({
    page,
    pageSize,
    sorting,
    filter,
    libraryUserId,
  });

  const { mutate: deleteSeries } = useDeleteSeriesBulk();
  const { mutate: mergeSeries } = useMergeSeriesBulk();
  const { mutate: updateSeries } = useUpdateSeries();
  const { mutate: updateLibrary } = useUpdateLibrarySeries();

  const [removeSeriesIds, setRemoveSeriesIds] = useState<string[]>([]);

  const [mergeTargetSeries, setMergeTargetSeries] = useState<
    SeriesDTO | undefined
  >(undefined);
  const [mergeSourceSeriesIds, setMergeSourceSeriesIds] = useState<string[]>(
    [],
  );
  const [mergeSeriesDialogOpen, setMergeSeriesDialogOpen] = useState(false);
  const mergeSeriesOpen = (selectedItemIds: string[]) => {
    // first element is target, all other source
    const targetSeriesId = selectedItemIds[0];
    const targetSeries = data?.items?.find((x) => x.id == targetSeriesId);
    setMergeTargetSeries(targetSeries);
    setMergeSourceSeriesIds(selectedItemIds.slice(1, selectedItemIds.length));

    setMergeSeriesDialogOpen(true);
  };

  if (isLoading) {
    return <LoadingCard delayed itemName="Series" showRandomFacts />;
  }

  if (isError) {
    return <RequestErrorCard itemName="series" onRetry={refetch} />;
  }

  return (
    <>
      <ManageItemsTable
        settingKey="manage-series"
        // data
        items={data?.items ?? []}
        isLoading={isLoading}
        totalItems={data?.totalCount ?? 0}
        // layout
        columns={columns}
        itemName="serie"
        // pagination & sorting
        page={page}
        pageSize={pageSize}
        sorting={sorting}
        filter={filter}
        setItemsTableParams={setItemsTableParams}
        // actions
        deleteAction={deleteSeries}
        deleteDescription="Are you sure you want to delete the selected series and all their books? They are deleted for everyone, also from the libraries of other profiles. This action cannot be undone."
        additionalActions={[
          view === MY_LIBRARY
            ? {
                label: "Remove from my library",
                action: setRemoveSeriesIds,
                icon: <RemoveCircleOutlineIcon />,
                disabled: (selected) => selected.length === 0,
              }
            : {
                label: "Add to my library",
                action: (seriesIds) =>
                  updateLibrary({ seriesIds, inLibrary: true }),
                icon: <LibraryAddIcon />,
                disabled: (selected) => selected.length === 0,
              },
          {
            label: "Merge Series",
            action: mergeSeriesOpen,
            icon: <AddLinkIcon />,
            disabled: (selected) => selected.length <= 1,
          },
        ]}
        // editing
        onRowEdit={(updatedSeries, originalSeries) => {
          const updatedJson = JSON.stringify(normalizeSeries(updatedSeries));
          const originalJson = JSON.stringify(normalizeSeries(originalSeries));
          if (updatedJson === originalJson) {
            // if no changes, return
            return;
          }

          updateSeries({
            ...updatedSeries,
            lastVolume: null,
            totalBooks: null,
          });
        }}
      />
      <RemoveFromLibraryDialog
        open={removeSeriesIds.length > 0}
        subject={`${removeSeriesIds.length} series`}
        onCancel={() => setRemoveSeriesIds([])}
        onConfirm={() => {
          updateLibrary({ seriesIds: removeSeriesIds, inLibrary: false });
          setRemoveSeriesIds([]);
        }}
      />
      <ConfirmDialog
        open={mergeSeriesDialogOpen}
        onCancel={() => setMergeSeriesDialogOpen(false)}
        onConfirm={() => {
          if (mergeTargetSeries?.id === undefined) {
            return;
          }

          mergeSeries({
            targetSeriesId: mergeTargetSeries.id,
            sourceSeriesIds: mergeSourceSeriesIds,
          });
          setMergeSeriesDialogOpen(false);
        }}
        title="Merge Series"
        description={`This will merge all books from ${mergeSourceSeriesIds.length} series into '${mergeTargetSeries?.name}'.`}
        confirmText="Merge"
        confirmColor="warning"
      />
    </>
  );
};
