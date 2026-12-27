import CancelIcon from "@mui/icons-material/Cancel";
import FolderOutlinedIcon from "@mui/icons-material/FolderOutlined";
import SearchIcon from "@mui/icons-material/Search";
import {
  Box,
  Button,
  IconButton,
  InputAdornment,
  Paper,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import type { TreeItemProps } from "@mui/x-tree-view";
import { RichTreeView, TreeItem, useTreeItemModel } from "@mui/x-tree-view";
import { type ReactElement, type Ref, useMemo, useState } from "react";

import type { FailedCloudFileImportDTO } from "../../../lib/api/KapitelShelf.Api/api";
import type { AdditionalAction } from "../../../shared/components/ManageItemsTable";
import { FormatFileSize } from "../../../shared/utils/FileUtils";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import type { FailedImportsTreeNode } from "../utils/FailedImportsTreeUtils";
import {
  BuildFailedImportsTree,
  GetFolders,
} from "../utils/FailedImportsTreeUtils";

const FolderLabel = ({
  node,
}: {
  node: FailedImportsTreeNode;
}): ReactElement => (
  <Stack direction="row" gap={1} alignItems="center">
    <FolderOutlinedIcon fontSize="small" color="action" />
    <Typography variant="body2" sx={{ wordBreak: "break-word" }}>
      {node.label}
    </Typography>
    <Typography variant="body2" color="text.secondary">
      ({node.fileIds?.length})
    </Typography>
  </Stack>
);

const FileLabel = ({
  file,
  folderLabel,
}: {
  file: FailedCloudFileImportDTO;
  folderLabel?: string;
}): ReactElement => (
  <Stack direction="row" gap={2} alignItems="center">
    <Box sx={{ flexGrow: 1, minWidth: 0 }}>
      <Typography variant="body2" sx={{ wordBreak: "break-word" }}>
        {folderLabel && (
          <Box component="span" color="text.secondary">
            {folderLabel} /{" "}
          </Box>
        )}
        {file.fileName}
      </Typography>
      {/* long texts are cut off, so show them on hover or touch */}
      <Tooltip
        title={
          <>
            {file.errorMessage}
            <br />
            {file.folder}
          </>
        }
        enterTouchDelay={0}
        leaveTouchDelay={10000}
      >
        <Typography
          variant="caption"
          color="text.secondary"
          component="div"
          noWrap
        >
          {file.errorMessage}
        </Typography>
      </Tooltip>
    </Box>
    <Typography
      variant="caption"
      color="text.secondary"
      noWrap
      sx={{ flexShrink: 0 }}
    >
      {FormatFileSize(file.fileSizeBytes ?? 0)}
    </Typography>
    <Typography
      variant="caption"
      color="text.secondary"
      noWrap
      sx={{ display: { xs: "none", md: "block" }, flexShrink: 0 }}
    >
      {FormatTime(file.failedAt, "datetime")}
    </Typography>
  </Stack>
);

const FailedImportsTreeItem = ({
  ref,
  ...props
}: TreeItemProps & { ref?: Ref<HTMLLIElement> }): ReactElement => {
  const node = useTreeItemModel<FailedImportsTreeNode>(props.itemId);

  return (
    <TreeItem
      {...props}
      ref={ref}
      label={
        node?.file ? (
          <FileLabel file={node.file} folderLabel={node.folderLabel} />
        ) : (
          node && <FolderLabel node={node} />
        )
      }
    />
  );
};

interface FailedImportsTreeProps {
  items: FailedCloudFileImportDTO[];
  isLoading: boolean;
  itemName: string;
  actions: AdditionalAction[];
}

export const FailedImportsTree = ({
  items,
  isLoading,
  itemName,
  actions,
}: FailedImportsTreeProps): ReactElement => {
  const [search, setSearch] = useState("");
  const [checkedIds, setCheckedIds] = useState<string[]>([]);
  const [collapsedIds, setCollapsedIds] = useState<string[]>([]);

  const { tree, folders, visibleIds } = useMemo(() => {
    const words = search.toLowerCase().split(" ").filter(Boolean);
    const visible = items.filter((x) => {
      const text = `${x.folder}/${x.fileName} ${x.errorMessage}`.toLowerCase();
      return words.every((word) => text.includes(word));
    });

    const nodes = BuildFailedImportsTree(visible);
    return {
      tree: nodes,
      folders: GetFolders(nodes),
      visibleIds: new Set(visible.map((x) => x.id ?? "")),
    };
  }, [items, search]);

  // never use files for an action that are hidden by the search or already resolved
  const selected = checkedIds.filter((id) => visibleIds.has(id));
  const selectedFolders = folders
    .filter((x) => x.fileIds?.every((id) => selected.includes(id)))
    .map((x) => x.id);

  return (
    <Paper variant="outlined">
      <Stack
        direction={{ xs: "column", md: "row" }}
        gap={1.5}
        justifyContent="space-between"
        alignItems={{ xs: "stretch", md: "center" }}
        p={1.5}
        borderBottom={1}
        borderColor="divider"
      >
        <TextField
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Search..."
          variant="standard"
          sx={{ width: 240 }}
          slotProps={{
            htmlInput: { "aria-label": `Search ${itemName}s` },
            input: {
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon fontSize="small" />
                </InputAdornment>
              ),
              endAdornment: search && (
                <InputAdornment position="end">
                  <IconButton
                    edge="end"
                    size="small"
                    aria-label="Clear search"
                    onClick={() => setSearch("")}
                  >
                    <CancelIcon fontSize="small" />
                  </IconButton>
                </InputAdornment>
              ),
            },
          }}
        />
        <Stack direction="row" gap={1} flexWrap="wrap" justifyContent="end">
          {actions.map(({ label, action, icon, disabled }) => (
            <Button
              key={label}
              size="small"
              variant="contained"
              color="secondary"
              startIcon={icon}
              disabled={isLoading || disabled?.(selected)}
              onClick={() => action(selected)}
            >
              {label}
            </Button>
          ))}
        </Stack>
      </Stack>

      <Box p={1} sx={{ opacity: isLoading ? 0.5 : 1 }}>
        {tree.length === 0 ? (
          <Typography color="text.secondary" textAlign="center" py={3}>
            No {itemName}s found
          </Typography>
        ) : (
          <RichTreeView<FailedImportsTreeNode, true>
            aria-label={`${itemName}s`}
            items={tree}
            slots={{ item: FailedImportsTreeItem }}
            multiSelect
            checkboxSelection
            selectionPropagation={{ parents: true, descendants: true }}
            selectedItems={[...selected, ...selectedFolders]}
            onSelectedItemsChange={(_, ids) =>
              setCheckedIds(ids.filter((id) => visibleIds.has(id)))
            }
            // show all results of a search
            expandedItems={folders
              .map((x) => x.id)
              .filter((id) => search !== "" || !collapsedIds.includes(id))}
            onItemExpansionToggle={(_, id, isExpanded) =>
              setCollapsedIds((prev) =>
                isExpanded ? prev.filter((x) => x !== id) : [...prev, id],
              )
            }
            expansionTrigger="iconContainer"
          />
        )}
      </Box>

      <Typography
        variant="body2"
        color="text.secondary"
        px={2}
        py={1.5}
        borderTop={1}
        borderColor="divider"
      >
        {selected.length > 0
          ? `${selected.length} of ${items.length} ${itemName}s selected`
          : `Total ${itemName}s: ${items.length}`}
      </Typography>
    </Paper>
  );
};
