import AddLinkIcon from "@mui/icons-material/AddLink";
import { Rating } from "@mui/material";
import { GridColDef } from "@mui/x-data-grid";
import { useState } from "react";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import {
  LinkColumn,
  ManageItemsTable,
} from "../../../shared/components/ManageItemsTable";
import { useItemsTableParams } from "../../../shared/hooks/useItemsTableParams";
import { SeriesDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import { useDeleteSeriesBulk } from "../hooks/api/useDeleteSeriesBulk";
import { useMergeSeriesBulk } from "../hooks/api/useMergeSeriesBulk";
import { useSeriesListSimpleQuery } from "../hooks/api/useSeriesListSimpleQuery";
import { useUpdateSeries } from "../hooks/api/useUpdateSeries";
import { normalizeSeries } from "../utils/SeriesUtils";
import { FormatTime } from "../../../shared/utils/TimeUtils";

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

  const { data, isLoading, isError, refetch } = useSeriesListSimpleQuery({
    page,
    pageSize,
    sorting,
    filter,
  });

  const { mutate: deleteSeries } = useDeleteSeriesBulk();
  const { mutate: mergeSeries } = useMergeSeriesBulk();
  const { mutate: updateSeries } = useUpdateSeries();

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
    return <LoadingCard useImage delayed itemName="Series" showRandomFacts />;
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
        additionalActions={[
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
