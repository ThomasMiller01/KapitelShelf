import ShelvesIcon from "@mui/icons-material/Shelves";
import {
  Box,
  Divider,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  ListSubheader,
  Stack,
  Typography,
} from "@mui/material";
import type { ReactElement, ReactNode } from "react";
import { Link, useLocation } from "react-router-dom";

import { ShelfCovers, usePinnedShelves } from "../../../features/shelves";
import { useWatchesSeries } from "../../../features/watchlist";
import { ResponsiveDrawer } from "../base/ResponsiveDrawer";
import {
  CompactNavigationItems,
  IsBelowUrl,
  NavigationItems,
  SettingsItem,
  SHELVES_URL,
  WatchlistItem,
} from "./NavigationItems";

interface SidebarProps {
  open: boolean;
  onClose: () => void;
}

/**
 * The navigation on larger screens. Collapsed, it only shows the main pages.
 */
export const Sidebar = ({ open, onClose }: SidebarProps): ReactElement => {
  const { pathname } = useLocation();
  const watchesSeries = useWatchesSeries();
  const items = (open ? NavigationItems : CompactNavigationItems).filter(
    (x) => x !== WatchlistItem || watchesSeries,
  );

  return (
    <ResponsiveDrawer
      open={open}
      onClose={onClose}
      name="KapitelShelf"
      logo="/logo.png"
      collapsible
    >
      <Stack component="nav" flexGrow={1} minHeight={0}>
        <Box sx={{ flexGrow: 1, minHeight: 0, overflowY: "auto" }}>
          <List>
            {items.map(({ name, icon, link, isActive }) => (
              <SidebarItem
                key={link}
                name={name}
                icon={icon}
                link={link}
                active={isActive(pathname)}
                collapsed={!open}
              />
            ))}
          </List>
          {open && <SidebarShelves pathname={pathname} />}
        </Box>

        <Divider />
        <List sx={{ flexShrink: 0 }}>
          <SidebarItem
            name={SettingsItem.name}
            icon={SettingsItem.icon}
            link={SettingsItem.link}
            active={SettingsItem.isActive(pathname)}
            collapsed={!open}
          />
        </List>
      </Stack>
    </ResponsiveDrawer>
  );
};

const SidebarShelves = ({ pathname }: { pathname: string }): ReactElement => {
  const { pinnedShelves } = usePinnedShelves();

  const isPinnedShelfOpen = pinnedShelves.some((x) =>
    IsBelowUrl(pathname, `${SHELVES_URL}/${x.id}`),
  );

  return (
    <>
      <Divider variant="middle" />
      <List
        subheader={
          pinnedShelves.length > 0 && (
            <ListSubheader
              disableSticky
              sx={{ bgcolor: "transparent", lineHeight: "36px", px: 3 }}
            >
              Pinned shelves
            </ListSubheader>
          )
        }
      >
        {pinnedShelves.map((shelf) => (
          <SidebarItem
            key={shelf.id}
            name={shelf.name ?? ""}
            icon={
              // the name is already part of the link
              <Box aria-hidden display="flex">
                <ShelfCovers shelf={shelf} height={28} maxCovers={2} />
              </Box>
            }
            link={`${SHELVES_URL}/${shelf.id}`}
            active={IsBelowUrl(pathname, `${SHELVES_URL}/${shelf.id}`)}
          />
        ))}
        <SidebarItem
          name={pinnedShelves.length > 0 ? "All shelves" : "Shelves"}
          icon={<ShelvesIcon />}
          link={SHELVES_URL}
          active={IsBelowUrl(pathname, SHELVES_URL) && !isPinnedShelfOpen}
        />
      </List>
    </>
  );
};

interface SidebarItemProps {
  name: string;
  icon: ReactNode;
  link: string;
  active: boolean;
  collapsed?: boolean;
}

const SidebarItem = ({
  name,
  icon,
  link,
  active,
  collapsed = false,
}: SidebarItemProps): ReactElement => (
  <ListItem disablePadding sx={{ px: 1.2, py: 0.3 }}>
    <ListItemButton
      component={Link}
      to={link}
      selected={active}
      aria-current={active ? "page" : undefined}
      sx={{
        minHeight: 48,
        borderRadius: collapsed ? "14px" : "24px",
        "&.Mui-selected, &.Mui-selected:hover": {
          bgcolor: "action.selected",
        },
        ...(collapsed && { flexDirection: "column", px: 0.5, py: 1 }),
      }}
    >
      <ListItemIcon sx={{ minWidth: collapsed ? 0 : 48 }}>{icon}</ListItemIcon>
      {collapsed ? (
        <Typography fontSize="0.8rem">{name}</Typography>
      ) : (
        <ListItemText
          primary={name}
          slotProps={{ primary: { noWrap: true, title: name } }}
        />
      )}
    </ListItemButton>
  </ListItem>
);
