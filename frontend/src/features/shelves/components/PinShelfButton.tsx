import PushPinIcon from "@mui/icons-material/PushPin";
import PushPinOutlinedIcon from "@mui/icons-material/PushPinOutlined";
import type { IconButtonProps } from "@mui/material";
import type { ReactElement } from "react";

import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { usePinnedShelves } from "../hooks/usePinnedShelves";

interface PinShelfButtonProps {
  shelf: ShelfDTO;
  sx?: IconButtonProps["sx"];
}

export const PinShelfButton = ({
  shelf,
  sx,
}: PinShelfButtonProps): ReactElement => {
  const { isPinned, togglePin, isLoaded } = usePinnedShelves();
  const pinned = isPinned(shelf.id);

  return (
    <IconButtonWithTooltip
      tooltip={pinned ? "Unpin shelf" : "Pin shelf"}
      aria-label={`Pin ${shelf.name}`}
      aria-pressed={pinned}
      // changing the pins before they are loaded would overwrite them
      disabled={!isLoaded}
      onClick={() => shelf.id && togglePin(shelf.id)}
      sx={sx}
    >
      {pinned ? <PushPinIcon /> : <PushPinOutlinedIcon />}
    </IconButtonWithTooltip>
  );
};
