import HomeIcon from "@mui/icons-material/Home";
import LibraryBooksIcon from "@mui/icons-material/LibraryBooks";
import SettingsIcon from "@mui/icons-material/Settings";
import ShelvesIcon from "@mui/icons-material/Shelves";
import TrackChangesIcon from "@mui/icons-material/TrackChanges";
import type { ReactElement } from "react";

export const SHELVES_URL = "/library/shelves";

export interface NavigationItem {
  name: string;
  icon: ReactElement;
  link: string;
  isActive: (pathname: string) => boolean;
}

export const IsBelowUrl = (pathname: string, url: string): boolean =>
  pathname === url || pathname.startsWith(`${url}/`);

const Home: NavigationItem = {
  name: "Home",
  icon: <HomeIcon />,
  link: "/",
  isActive: (pathname) => pathname === "/",
};

const Library: NavigationItem = {
  name: "Library",
  icon: <LibraryBooksIcon />,
  link: "/library",
  isActive: (pathname) =>
    IsBelowUrl(pathname, "/library") && !IsBelowUrl(pathname, SHELVES_URL),
};

const Shelves: NavigationItem = {
  name: "Shelves",
  icon: <ShelvesIcon />,
  link: SHELVES_URL,
  isActive: (pathname) => IsBelowUrl(pathname, SHELVES_URL),
};

export const WatchlistItem: NavigationItem = {
  name: "Watchlist",
  icon: <TrackChangesIcon />,
  link: "/watchlist",
  isActive: (pathname) => IsBelowUrl(pathname, "/watchlist"),
};

export const SettingsItem: NavigationItem = {
  name: "Settings",
  icon: <SettingsIcon />,
  link: "/settings",
  isActive: (pathname) => IsBelowUrl(pathname, "/settings"),
};

/**
 * The main pages in the collapsed sidebar.
 */
export const CompactNavigationItems = [Home, Library, Shelves, WatchlistItem];

/**
 * The main pages on small screens, where the watchlist is part of the profile menu.
 */
export const BottomNavigationItems = [Home, Library, Shelves, SettingsItem];

/**
 * The main pages without the shelves, which have their own section in the open sidebar.
 */
export const NavigationItems = [Home, Library, WatchlistItem];
