import BlockIcon from "@mui/icons-material/Block";
import CheckCircleIcon from "@mui/icons-material/CheckCircle";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import LockResetIcon from "@mui/icons-material/LockReset";
import MoreVertIcon from "@mui/icons-material/MoreVert";
import {
  Button,
  IconButton,
  ListItemIcon,
  Menu,
  MenuItem,
  Stack,
  styled,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { AccountDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { useMobile } from "../../../shared/hooks/useMobile";

// smaller than the "small" size, to fit into the compact table rows
const ApproveButton = styled(Button)({
  minWidth: 0,
  padding: "1px 8px",
  lineHeight: 1.6,
});

export type AccountAction =
  | "approve"
  | "edit"
  | "password"
  | "disable"
  | "delete";

interface AccountActionsProps {
  account: AccountDTO;
  isOwn: boolean;
  onAction: (action: AccountAction) => void;
}

export const AccountActions = ({
  account,
  isOwn,
  onAction,
}: AccountActionsProps): ReactElement => {
  const [anchorEl, setAnchorEl] = useState<HTMLElement | null>(null);
  const { isMobile } = useMobile();

  // neither the own role nor the username of an external account can be changed
  const canEdit = !(isOwn && account.provider);

  // there is no space for the edit button on mobile, so it is part of the menu
  const hasMenu = !isOwn || (isMobile && canEdit);

  return (
    <Stack
      direction="row"
      spacing={0.5}
      alignItems="center"
      justifyContent="end"
      height="100%"
    >
      {!account.role && !account.isDisabled && (
        <ApproveButton
          variant="contained"
          aria-label={`Approve ${account.username}`}
          onClick={() => onAction("approve")}
          sx={{ mr: "8px !important" }}
        >
          Approve
        </ApproveButton>
      )}
      {canEdit && !isMobile && (
        <IconButtonWithTooltip
          tooltip="Edit"
          aria-label={`Edit ${account.username}`}
          size="small"
          onClick={() => onAction("edit")}
        >
          <EditIcon fontSize="small" />
        </IconButtonWithTooltip>
      )}
      {/* keep the space, so that the buttons of all rows are aligned */}
      <IconButton
        aria-label={`More actions for ${account.username}`}
        size="small"
        onClick={(event) => setAnchorEl(event.currentTarget)}
        sx={{ visibility: hasMenu ? undefined : "hidden" }}
      >
        <MoreVertIcon fontSize="small" />
      </IconButton>
      <Menu
        anchorEl={anchorEl}
        open={anchorEl !== null}
        onClose={() => setAnchorEl(null)}
        onClick={() => setAnchorEl(null)}
      >
        {canEdit && isMobile && (
          <MenuItem onClick={() => onAction("edit")}>
            <ListItemIcon>
              <EditIcon fontSize="small" />
            </ListItemIcon>
            Edit
          </MenuItem>
        )}
        {/* external accounts have no password in KapitelShelf */}
        {!isOwn && !account.provider && (
          <MenuItem onClick={() => onAction("password")}>
            <ListItemIcon>
              <LockResetIcon fontSize="small" />
            </ListItemIcon>
            Reset password
          </MenuItem>
        )}
        {!isOwn && (
          <MenuItem
            onClick={() => onAction("disable")}
            sx={{ color: "warning.main" }}
          >
            <ListItemIcon>
              {account.isDisabled ? (
                <CheckCircleIcon fontSize="small" color="warning" />
              ) : (
                <BlockIcon fontSize="small" color="warning" />
              )}
            </ListItemIcon>
            {account.isDisabled ? "Enable" : "Disable"}
          </MenuItem>
        )}
        {!isOwn && (
          <MenuItem
            onClick={() => onAction("delete")}
            sx={{ color: "error.main" }}
          >
            <ListItemIcon>
              <DeleteIcon fontSize="small" color="error" />
            </ListItemIcon>
            Delete
          </MenuItem>
        )}
      </Menu>
    </Stack>
  );
};
