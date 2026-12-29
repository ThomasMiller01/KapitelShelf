import AutoStoriesIcon from "@mui/icons-material/AutoStories";
import KeyboardArrowDownIcon from "@mui/icons-material/KeyboardArrowDown";
import PeopleAltIcon from "@mui/icons-material/PeopleAlt";
import PublicIcon from "@mui/icons-material/Public";
import type { ButtonBaseProps } from "@mui/material";
import {
  Box,
  ButtonBase,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
} from "@mui/material";
import type { ReactElement, ReactNode } from "react";
import { useState } from "react";

import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { ShelfProfileAvatar } from "../../shelves/components/ShelfProfileAvatar";
import { useUsersList } from "../../user/hooks/api/useUsersList";
import { ALL_BOOKS, MY_LIBRARY, useLibraryView } from "../hooks/useLibraryView";

/**
 * Switch between the own library, the library of another profile and all books.
 */
export const LibraryViewSwitch = (): ReactElement => {
  const { profile } = useUserProfile();
  const { view, setView } = useLibraryView();
  const { data: users } = useUsersList();
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null);

  const others = users?.filter((user) => user.id !== profile?.id) ?? [];
  const selectedOther = others.find((user) => user.id === view);

  return (
    <Box
      role="group"
      aria-label="Show books of"
      sx={{
        display: "inline-flex",
        gap: 0.5,
        p: 0.5,
        width: { xs: "100%", sm: "auto" },
        maxWidth: "100%",
        borderRadius: 999,
        bgcolor: "action.hover",
      }}
    >
      <Segment
        selected={view === MY_LIBRARY}
        icon={<AutoStoriesIcon />}
        onClick={() => setView(MY_LIBRARY)}
      >
        My library
      </Segment>
      <Segment
        selected={view === ALL_BOOKS}
        icon={<PublicIcon />}
        onClick={() => setView(ALL_BOOKS)}
      >
        All books
      </Segment>
      {others.length > 0 && (
        <Segment
          selected={selectedOther !== undefined}
          icon={
            selectedOther ? (
              <ShelfProfileAvatar user={selectedOther} size={20} />
            ) : (
              <PeopleAltIcon />
            )
          }
          endIcon={<KeyboardArrowDownIcon />}
          aria-haspopup="menu"
          aria-expanded={menuAnchor !== null}
          onClick={(event) => setMenuAnchor(event.currentTarget)}
        >
          {selectedOther?.username ?? "Others"}
        </Segment>
      )}
      <Menu
        anchorEl={menuAnchor}
        open={menuAnchor !== null}
        onClose={() => setMenuAnchor(null)}
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
        transformOrigin={{ vertical: "top", horizontal: "right" }}
        slotProps={{ paper: { sx: { mt: 1, minWidth: 200, maxHeight: 400 } } }}
      >
        {others.map((user) => (
          <MenuItem
            key={user.id}
            selected={user.id === view}
            onClick={() => {
              setView(user.id ?? MY_LIBRARY);
              setMenuAnchor(null);
            }}
          >
            <ListItemIcon>
              <ShelfProfileAvatar user={user} size={28} />
            </ListItemIcon>
            <ListItemText>{user.username}</ListItemText>
          </MenuItem>
        ))}
      </Menu>
    </Box>
  );
};

interface SegmentProps extends ButtonBaseProps {
  selected: boolean;
  icon: ReactNode;
  endIcon?: ReactNode;
}

const Segment = ({
  selected,
  icon,
  endIcon,
  children,
  ...props
}: SegmentProps): ReactElement => (
  <ButtonBase
    aria-pressed={selected}
    sx={{
      flex: { xs: "1 1 auto", sm: "none" },
      minWidth: 0,
      minHeight: 36,
      px: { xs: 1, sm: 2 },
      gap: { xs: 0.5, sm: 1 },
      borderRadius: 999,
      typography: "body2",
      fontWeight: 500,
      whiteSpace: "nowrap",
      color: selected ? "primary.contrastText" : "text.secondary",
      bgcolor: selected ? "primary.main" : "transparent",
      transition: "background-color 0.2s, color 0.2s",
      "&:hover": selected
        ? undefined
        : { color: "text.primary", bgcolor: "action.hover" },
      "&.Mui-focusVisible": {
        outline: "2px solid",
        outlineColor: "text.primary",
        outlineOffset: 2,
      },
      "& .MuiSvgIcon-root": { fontSize: "1.15rem" },
    }}
    {...props}
  >
    {/* on small screens only the selected icon, so the labels are not cut off */}
    <Box
      component="span"
      sx={{ display: { xs: selected ? "flex" : "none", sm: "flex" } }}
    >
      {icon}
    </Box>
    <Box component="span" overflow="hidden" textOverflow="ellipsis">
      {children}
    </Box>
    {endIcon}
  </ButtonBase>
);
