import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import LibraryAddIcon from "@mui/icons-material/LibraryAdd";
import ReplayIcon from "@mui/icons-material/Replay";
import SwapHorizIcon from "@mui/icons-material/SwapHoriz";
import VisibilityOffIcon from "@mui/icons-material/VisibilityOff";
import {
  Box,
  FormControlLabel,
  Paper,
  Stack,
  Switch,
  Tooltip,
  Typography,
} from "@mui/material";
import type { GridColDef, GridRenderCellParams } from "@mui/x-data-grid";
import { type ReactElement, useEffect, useState } from "react";

import type { FailedCloudFileImportDTO } from "../../../lib/api/KapitelShelf.Api/api";
import {
  DuplicateHandlingDTO,
  ImportErrorReasonDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { ManageItemsTable } from "../../../shared/components/ManageItemsTable";
import { useItemsTableParams } from "../../../shared/hooks/useItemsTableParams";
import { FormatFileSize } from "../../../shared/utils/FileUtils";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import { useFailedImports } from "../hooks/api/useFailedImports";
import { useIgnoreFailedImports } from "../hooks/api/useIgnoreFailedImports";
import { useRetryFailedImports } from "../hooks/api/useRetryFailedImports";

// long texts are cut off, so show them on hover or touch
const renderText = ({ value }: GridRenderCellParams): ReactElement => (
  <Tooltip title={value} enterTouchDelay={0} leaveTouchDelay={10000}>
    <span>{value}</span>
  </Tooltip>
);

const columns: GridColDef<FailedCloudFileImportDTO>[] = [
  {
    field: "fileName",
    headerName: "Name",
    minWidth: 200,
    flex: 1,
    renderCell: renderText,
  },
  {
    field: "errorMessage",
    headerName: "Error",
    minWidth: 250,
    flex: 2,
    renderCell: renderText,
  },
  {
    field: "folder",
    headerName: "Folder",
    minWidth: 150,
    flex: 1,
    renderCell: renderText,
  },
  {
    field: "fileSizeBytes",
    headerName: "Size",
    width: 100,
    align: "right",
    headerAlign: "right",
    valueFormatter: (value) => FormatFileSize(value),
  },
  {
    field: "failedAt",
    headerName: "Date",
    width: 190,
    valueFormatter: (value) => FormatTime(value, "datetime"),
  },
];

// the book exists once and already has a file, that can be replaced
const canReplaceFile = ({ reason }: FailedCloudFileImportDTO): boolean =>
  reason === ImportErrorReasonDTO.NUMBER_1;

// the book already exists in any way
const canImportAsNew = ({ reason }: FailedCloudFileImportDTO): boolean =>
  reason !== undefined && reason !== ImportErrorReasonDTO.NUMBER_0;

interface FailedImportsListProps {
  storageId: string;
}

export const FailedImportsList = ({
  storageId,
}: FailedImportsListProps): ReactElement => {
  const { page, pageSize, setItemsTableParams } = useItemsTableParams({
    defaultPageSize: 15,
  });
  const [showIgnored, setShowIgnored] = useState(false);
  const [replaceIds, setReplaceIds] = useState<string[]>([]);

  const { data, isLoading, isError, refetch, isPlaceholderData } =
    useFailedImports({ storageId, page, pageSize, ignored: showIgnored });

  const { mutate: retryImports } = useRetryFailedImports(storageId);
  const { mutate: ignoreImports } = useIgnoreFailedImports(storageId);

  // go back to the last page, when all files of the current page are resolved
  const totalCount = data?.totalCount ?? 0;
  const lastPage = Math.max(1, Math.ceil(totalCount / pageSize));
  const isPageMissing =
    data !== undefined && !isPlaceholderData && page > lastPage;
  useEffect(() => {
    if (isPageMissing) {
      setItemsTableParams({ nextPage: lastPage });
    }
  }, [isPageMissing, lastPage]);

  // an action is only available, if it can be used for all selected files
  const isDisabledFor =
    (isAllowed: (item: FailedCloudFileImportDTO) => boolean) =>
    (selected: string[]): boolean =>
      selected.length === 0 ||
      !selected.every((id) =>
        data?.items?.some((item) => item.id === id && isAllowed(item))
      );

  if (isLoading) {
    return <LoadingCard delayed itemName="Failed Imports" small />;
  }

  if (isError) {
    return (
      <RequestErrorCard itemName="failed imports" onRetry={refetch} small />
    );
  }

  return (
    <Box component="section" aria-label="Failed imports">
      <Stack
        direction="row"
        justifyContent="space-between"
        alignItems="center"
        flexWrap="wrap"
        columnGap={2}
        mb={1}
      >
        <Typography variant="h6">
          {showIgnored ? "Ignored Files" : "Failed Imports"}
        </Typography>
        <FormControlLabel
          control={
            <Switch
              size="small"
              checked={showIgnored}
              onChange={(_, checked) => {
                setShowIgnored(checked);
                setItemsTableParams({ nextPage: 1 });
              }}
            />
          }
          label="Show ignored"
          sx={{ mr: 0 }}
        />
      </Stack>
      {totalCount === 0 ? (
        <Paper variant="outlined">
          <Stack alignItems="center" gap={1} py={5} color="text.secondary">
            {!showIgnored && (
              <CheckCircleOutlineIcon color="success" fontSize="large" />
            )}
            <Typography>
              {showIgnored
                ? "There are no ignored files."
                : "There are no failed imports."}
            </Typography>
          </Stack>
        </Paper>
      ) : (
        <ManageItemsTable
          // reset the selection when switching the list
          key={String(showIgnored)}
          settingKey="cloudstorage-failed-imports"
          // data
          items={data?.items ?? []}
          isLoading={isPlaceholderData}
          totalItems={totalCount}
          // layout
          columns={columns}
          itemName={showIgnored ? "ignored file" : "failed import"}
          // pagination
          page={page}
          pageSize={pageSize}
          setItemsTableParams={setItemsTableParams}
          // actions
          additionalActions={[
            {
              label: "Retry",
              icon: <ReplayIcon />,
              action: (selected) => retryImports({ failedImportIds: selected }),
              disabled: (selected) => selected.length === 0,
            },
            {
              label: "Replace File",
              icon: <SwapHorizIcon />,
              action: setReplaceIds,
              disabled: isDisabledFor(canReplaceFile),
            },
            {
              label: "Import as New Book",
              icon: <LibraryAddIcon />,
              action: (selected) =>
                retryImports({
                  failedImportIds: selected,
                  duplicateHandling: DuplicateHandlingDTO.NUMBER_2,
                }),
              disabled: isDisabledFor(canImportAsNew),
            },
            ...(showIgnored
              ? []
              : [
                  {
                    label: "Ignore",
                    icon: <VisibilityOffIcon />,
                    action: ignoreImports,
                    disabled: (selected: string[]) => selected.length === 0,
                  },
                ]),
          ]}
        />
      )}
      <ConfirmDialog
        open={replaceIds.length > 0}
        onCancel={() => setReplaceIds([])}
        onConfirm={() => {
          retryImports({
            failedImportIds: replaceIds,
            duplicateHandling: DuplicateHandlingDTO.NUMBER_1,
          });
          setReplaceIds([]);
        }}
        title="Replace File"
        description="The current files of the existing books are deleted and replaced by the selected files. This action cannot be undone."
        confirmText="Replace"
      />
    </Box>
  );
};
