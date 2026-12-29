import ArrowBackIcon from "@mui/icons-material/ArrowBack";
import CheckIcon from "@mui/icons-material/Check";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import LogoutIcon from "@mui/icons-material/Logout";
import MoreVertIcon from "@mui/icons-material/MoreVert";
import PersonAddIcon from "@mui/icons-material/PersonAdd";
import SwapVertIcon from "@mui/icons-material/SwapVert";
import {
  Box,
  Button,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, type ReactNode, useState } from "react";
import { Link } from "react-router-dom";

import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { IsShelfShared } from "../utils/ShelfUtils";
import { PinShelfButton } from "./PinShelfButton";
import { ShelfBackdrop, ShelfCovers } from "./ShelfCovers";
import { ShelfPeople } from "./ShelfProfileAvatar";

export type ShelfAction = "edit" | "share" | "delete" | "leave";

interface ShelfHeaderProps {
  shelf: ShelfDTO;
  isOwner: boolean;
  organize: boolean;
  onOrganizeChange: (organize: boolean) => void;
  onAction: (action: ShelfAction) => void;
}

export const ShelfHeader = ({
  shelf,
  isOwner,
  organize,
  onOrganizeChange,
  onAction,
}: ShelfHeaderProps): ReactElement => {
  const isShared = IsShelfShared(shelf);
  const buttonSx = { borderRadius: "20px", textTransform: "none" };

  return (
    <Box
      sx={{
        position: "relative",
        overflow: "hidden",
        borderRadius: { xs: 0, sm: "20px" },
        m: { xs: 0, sm: "20px 24px 0" },
      }}
    >
      <ShelfBackdrop shelf={shelf} />
      {/* keep the text readable on every cover */}
      <Box
        sx={{
          position: "absolute",
          inset: 0,
          bgcolor: "background.paper",
          opacity: 0.72,
        }}
      />

      <Stack
        direction="row"
        alignItems="center"
        justifyContent="space-between"
        spacing={4}
        sx={{ position: "relative", p: { xs: 2, sm: 3 } }}
      >
        <Stack spacing={1.5} minWidth={0} flexGrow={1}>
          <Stack direction="row" alignItems="center" spacing={1}>
            <IconButtonWithTooltip
              tooltip="Go to shelves"
              aria-label="Go to shelves"
              component={Link}
              to="/library/shelves"
              edge="start"
              color="inherit"
            >
              <ArrowBackIcon />
            </IconButtonWithTooltip>
            <Typography
              variant="h4"
              component="h1"
              fontWeight={600}
              sx={{ wordBreak: "break-word" }}
            >
              {shelf.name}
            </Typography>
          </Stack>

          {shelf.description && (
            <Typography
              sx={{
                whiteSpace: "pre-line",
                wordBreak: "break-word",
                maxWidth: 700,
              }}
            >
              {shelf.description}
            </Typography>
          )}

          <Stack direction="row" alignItems="center" spacing={1.5}>
            {isShared && <ShelfPeople shelf={shelf} size={32} />}
            <Typography variant="body2" color="text.secondary">
              {shelf.totalSeries} series
              {isShared &&
                ` • Shared by ${isOwner ? "you" : shelf.owner?.username}`}
            </Typography>
          </Stack>

          <Stack direction="row" alignItems="center" spacing={1}>
            {(organize || (shelf.totalSeries ?? 0) > 0) && (
              <Button
                variant="contained"
                disableElevation
                startIcon={organize ? <CheckIcon /> : <SwapVertIcon />}
                onClick={() => onOrganizeChange(!organize)}
                sx={buttonSx}
              >
                {organize ? "Done" : "Organize"}
              </Button>
            )}
            {isOwner && (
              <Button
                variant="outlined"
                startIcon={<PersonAddIcon />}
                onClick={() => onAction("share")}
                sx={buttonSx}
              >
                Share
              </Button>
            )}
            <PinShelfButton shelf={shelf} />
            <OptionsMenu isOwner={isOwner} onAction={onAction} />
          </Stack>
        </Stack>

        <Box sx={{ display: { xs: "none", md: "block" }, flexShrink: 0 }}>
          <ShelfCovers shelf={shelf} height={170} />
        </Box>
      </Stack>
    </Box>
  );
};

interface OptionsMenuProps {
  isOwner: boolean;
  onAction: (action: ShelfAction) => void;
}

const OptionsMenu = ({ isOwner, onAction }: OptionsMenuProps): ReactElement => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);

  const item = (
    action: ShelfAction,
    text: string,
    icon: ReactNode,
  ): ReactElement => (
    <MenuItem
      key={action}
      onClick={() => {
        setAnchorEl(null);
        onAction(action);
      }}
    >
      <ListItemIcon>{icon}</ListItemIcon>
      <ListItemText>{text}</ListItemText>
    </MenuItem>
  );

  return (
    <>
      <IconButtonWithTooltip
        tooltip="More options"
        aria-label="More options"
        onClick={(event) => setAnchorEl(event.currentTarget)}
      >
        <MoreVertIcon />
      </IconButtonWithTooltip>
      <Menu
        anchorEl={anchorEl}
        open={Boolean(anchorEl)}
        onClose={() => setAnchorEl(null)}
        slotProps={{ paper: { sx: { borderRadius: "12px" } } }}
      >
        {isOwner
          ? [
              item("edit", "Edit shelf", <EditIcon />),
              item("delete", "Delete shelf", <DeleteIcon />),
            ]
          : item("leave", "Leave shelf", <LogoutIcon />)}
      </Menu>
    </>
  );
};
