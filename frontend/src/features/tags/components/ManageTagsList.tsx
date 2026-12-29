import AddLinkIcon from "@mui/icons-material/AddLink";
import { GridColDef } from "@mui/x-data-grid";
import { useState } from "react";
import { TagDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { ManageItemsTable } from "../../../shared/components/ManageItemsTable";
import { useItemsTableParams } from "../../../shared/hooks/useItemsTableParams";
import { useLibraryView } from "../../library";
import { useDeleteTagsBulk } from "../hooks/api/useDeleteTagsBulk";
import { useMergeTagsBulk } from "../hooks/api/useMergeTagsBulk";
import { useTagsListQuery } from "../hooks/api/useTagsListQuery";
import { useUpdateTag } from "../hooks/api/useUpdateTag";
import { normalizeTag } from "../utils/TagUtils";

export const columns: GridColDef<TagDTO>[] = [
  {
    field: "name",
    headerName: "Tag",
    minWidth: 300,
    sortable: true,
    editable: true,
    valueGetter: (_, row) => row.name ?? "-",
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
];

export const ManageTagsList = () => {
  const { page, pageSize, sorting, filter, setItemsTableParams } =
    useItemsTableParams({
      defaultPageSize: 15,
    });
  const { libraryUserId } = useLibraryView();

  const { data, isLoading, isError, refetch } = useTagsListQuery({
    page,
    pageSize,
    sorting,
    filter,
    libraryUserId,
  });

  const { mutate: deleteTags } = useDeleteTagsBulk();
  const { mutate: updateTags } = useUpdateTag();
  const { mutate: mergeTags } = useMergeTagsBulk();

  const [mergeTargetTag, setMergeTargetTag] = useState<TagDTO | undefined>(
    undefined,
  );
  const [mergeSourceTagIds, setMergeSourceTagIds] = useState<string[]>([]);
  const [mergeTagsDialogOpen, setMergeTagsDialogOpen] = useState(false);
  const mergeTagsOpen = (selectedItemIds: string[]) => {
    // first element is target, all other source
    const targetTagId = selectedItemIds[0];
    const targetTag = data?.items?.find((x) => x.id == targetTagId);
    setMergeTargetTag(targetTag);
    setMergeSourceTagIds(selectedItemIds.slice(1, selectedItemIds.length));

    setMergeTagsDialogOpen(true);
  };

  if (isLoading) {
    return <LoadingCard delayed itemName="Tags" showRandomFacts />;
  }

  if (isError) {
    return <RequestErrorCard itemName="tags" onRetry={refetch} />;
  }

  return (
    <>
      <ManageItemsTable
        settingKey="manage-tags"
        // data
        items={data?.items ?? []}
        isLoading={isLoading}
        totalItems={data?.totalCount ?? 0}
        // layout
        columns={columns}
        itemName="tag"
        // pagination & sorting
        page={page}
        pageSize={pageSize}
        sorting={sorting}
        filter={filter}
        setItemsTableParams={setItemsTableParams}
        // actions
        deleteAction={deleteTags}
        deleteDescription="Are you sure you want to delete the selected tags? They are removed from the books of all profiles. The books are kept. This action cannot be undone."
        additionalActions={[
          {
            label: "Merge Tags",
            action: mergeTagsOpen,
            icon: <AddLinkIcon />,
            disabled: (selected) => selected.length <= 1,
          },
        ]}
        // editing
        onRowEdit={(updatedTag, originalTag) => {
          const updatedJson = JSON.stringify(normalizeTag(updatedTag));
          const originalJson = JSON.stringify(normalizeTag(originalTag));
          if (updatedJson === originalJson) {
            // if no changes, return
            return;
          }

          updateTags({ ...updatedTag, totalBooks: null });
        }}
      />
      <ConfirmDialog
        open={mergeTagsDialogOpen}
        onCancel={() => setMergeTagsDialogOpen(false)}
        onConfirm={() => {
          if (mergeTargetTag?.id === undefined) {
            return;
          }

          mergeTags({
            targetTagId: mergeTargetTag.id,
            sourceTagsIds: mergeSourceTagIds,
          });
          setMergeTagsDialogOpen(false);
        }}
        title="Merge Tags"
        description={`This will merge ${mergeSourceTagIds.length} tags into '${mergeTargetTag?.name}'.`}
        confirmText="Merge"
        confirmColor="warning"
      />
    </>
  );
};
