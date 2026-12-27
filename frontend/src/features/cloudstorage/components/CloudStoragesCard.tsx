import DeleteIcon from "@mui/icons-material/Delete";
import DriveFileMoveIcon from "@mui/icons-material/DriveFileMove";
import ErrorOutlineIcon from "@mui/icons-material/ErrorOutline";
import FolderIcon from "@mui/icons-material/Folder";
import MoreVertIcon from "@mui/icons-material/MoreVert";
import SearchIcon from "@mui/icons-material/Search";
import SyncIcon from "@mui/icons-material/Sync";
import {
  alpha,
  Avatar,
  Box,
  Button,
  Chip,
  Divider,
  IconButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";
import { Link } from "react-router-dom";

import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useCloudStorageActions } from "../hooks/useCloudStorageActions";
import {
  CloudTypeToColor,
  CloudTypeToString,
} from "../utils/CloudStorageUtils";
import { CloudStorageDownloadStatus } from "./CloudStorageDownloadStatus";

interface CloudStorageCardProps {
  cloudstorage: CloudStorageDTO;
  startOAuthFlow: () => void;
  update: () => void;
}

export const CloudStorageCard = ({
  cloudstorage,
  startOAuthFlow,
  update,
}: CloudStorageCardProps): ReactElement => {
  const { dialogs, ...actions } = useCloudStorageActions({
    cloudstorage,
    update,
  });

  const color = CloudTypeToColor(cloudstorage.type);
  const failedImports = cloudstorage.failedImportsCount ?? 0;

  return (
    <Paper
      variant="outlined"
      sx={{
        position: "relative",
        display: "flex",
        flexDirection: "column",
        minWidth: 0,
        overflow: "hidden",
        transition: "border-color 0.2s, box-shadow 0.2s",
        "&:hover, &:focus-within": {
          borderColor: color,
          boxShadow: 3,
        },
      }}
    >
      <Stack
        direction="row"
        gap={1.5}
        alignItems="center"
        // leave space for the actions
        sx={{ p: 2, pr: 7 }}
      >
        <Avatar sx={{ bgcolor: alpha(color, 0.16), color: "text.primary" }}>
          {cloudstorage.cloudOwnerName?.trim().charAt(0).toUpperCase()}
        </Avatar>
        <Box sx={{ minWidth: 0 }}>
          <Typography
            variant="subtitle1"
            fontWeight="medium"
            lineHeight={1.3}
            noWrap
            title={cloudstorage.cloudOwnerName ?? ""}
          >
            {cloudstorage.cloudOwnerName}
          </Typography>
          <Typography
            variant="body2"
            color="text.secondary"
            noWrap
            title={cloudstorage.cloudOwnerEmail ?? ""}
          >
            {cloudstorage.cloudOwnerEmail}
          </Typography>
        </Box>
      </Stack>

      <Stack spacing={1.5} sx={{ px: 2, pb: 2 }}>
        <Stack
          direction="row"
          gap={1}
          alignItems="center"
          color="text.secondary"
        >
          <FolderIcon fontSize="small" />
          <Typography
            variant="body2"
            noWrap
            title={cloudstorage.cloudDirectory ?? ""}
          >
            {cloudstorage.cloudDirectory ?? "No directory selected"}
          </Typography>
        </Stack>
        <Stack direction="row" gap={1} flexWrap="wrap">
          <CloudStorageDownloadStatus cloudstorage={cloudstorage} />
          {failedImports > 0 && (
            <Chip
              size="small"
              variant="outlined"
              color="error"
              icon={<ErrorOutlineIcon />}
              label={`${failedImports} failed import${
                failedImports === 1 ? "" : "s"
              }`}
            />
          )}
        </Stack>
      </Stack>

      {/* covers the card, but not the actions below */}
      <Box
        component={Link}
        to={`/settings/cloudstorages/${cloudstorage.id}`}
        aria-label={`Open ${CloudTypeToString(cloudstorage.type)} storage of ${
          cloudstorage.cloudOwnerName
        }`}
        sx={{ position: "absolute", inset: 0, zIndex: 1 }}
      />

      {/* the next step, if the storage is not set up yet */}
      {(cloudstorage.needsReAuthentication || !cloudstorage.cloudDirectory) && (
        <Box sx={{ px: 2, pb: 2, mt: "auto" }}>
          <Button
            fullWidth
            variant="contained"
            size="small"
            color={cloudstorage.needsReAuthentication ? "error" : "primary"}
            onClick={
              cloudstorage.needsReAuthentication
                ? startOAuthFlow
                : actions.changeDirectory
            }
            sx={{ zIndex: 2 }}
          >
            {cloudstorage.needsReAuthentication
              ? "Re-Authenticate"
              : "Select Directory"}
          </Button>
        </Box>
      )}

      <Box sx={{ position: "absolute", top: 16, right: 12, zIndex: 2 }}>
        <ActionsMenu
          {...actions}
          disableDirectory={cloudstorage.needsReAuthentication}
        />
      </Box>
      {dialogs}
    </Paper>
  );
};

interface ActionsMenuProps {
  syncStorage: () => void;
  scanStorage: () => void;
  changeDirectory: () => void;
  deleteStorage: () => void;
  disableDirectory?: boolean;
}

const ActionsMenu = ({
  syncStorage,
  scanStorage,
  changeDirectory,
  deleteStorage,
  disableDirectory,
}: ActionsMenuProps): ReactElement => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);

  const closeAnd = (action: () => void) => (): void => {
    setAnchorEl(null);
    action();
  };

  return (
    <>
      <IconButton
        aria-label="Storage actions"
        size="small"
        onClick={(event) => setAnchorEl(event.currentTarget)}
      >
        <MoreVertIcon fontSize="small" />
      </IconButton>
      <Menu
        anchorEl={anchorEl}
        open={Boolean(anchorEl)}
        onClose={() => setAnchorEl(null)}
      >
        <MenuItem onClick={closeAnd(syncStorage)}>
          <ListItemIcon>
            <SyncIcon />
          </ListItemIcon>
          <ListItemText>Sync with Cloud</ListItemText>
        </MenuItem>
        <MenuItem onClick={closeAnd(scanStorage)}>
          <ListItemIcon>
            <SearchIcon />
          </ListItemIcon>
          <ListItemText>Scan for Books</ListItemText>
        </MenuItem>
        <MenuItem
          onClick={closeAnd(changeDirectory)}
          disabled={disableDirectory}
        >
          <ListItemIcon>
            <DriveFileMoveIcon />
          </ListItemIcon>
          <ListItemText>Change Directory</ListItemText>
        </MenuItem>
        <Divider />
        <MenuItem
          onClick={closeAnd(deleteStorage)}
          sx={{ color: "error.main" }}
        >
          <ListItemIcon>
            <DeleteIcon color="error" />
          </ListItemIcon>
          <ListItemText>Delete</ListItemText>
        </MenuItem>
      </Menu>
    </>
  );
};
