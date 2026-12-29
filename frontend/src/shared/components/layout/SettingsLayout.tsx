import ArrowBackIcon from "@mui/icons-material/ArrowBack";
import AssignmentIcon from "@mui/icons-material/Assignment";
import ChevronRightIcon from "@mui/icons-material/ChevronRight";
import CloudIcon from "@mui/icons-material/Cloud";
import EditNoteIcon from "@mui/icons-material/EditNote";
import InfoIcon from "@mui/icons-material/Info";
import ManageAccountsIcon from "@mui/icons-material/ManageAccounts";
import TuneIcon from "@mui/icons-material/Tune";
import {
  Box,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  type Theme,
  Typography,
  useMediaQuery,
} from "@mui/material";
import type { ReactElement } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";

import { useAuth } from "../../hooks/useAuth";
import { useGoBack } from "../../hooks/useGoBack";
import { IsBelowUrl } from "../navigation/NavigationItems";

const SETTINGS_URL = "/settings";

const SettingsPages = [
  {
    name: "General",
    icon: <TuneIcon />,
    link: `${SETTINGS_URL}/general`,
    adminOnly: true,
  },
  {
    name: "Manage Library",
    icon: <EditNoteIcon />,
    link: `${SETTINGS_URL}/manage-library`,
  },
  {
    name: "Cloud Storages",
    icon: <CloudIcon />,
    link: `${SETTINGS_URL}/cloudstorages`,
  },
  {
    name: "Tasks",
    icon: <AssignmentIcon />,
    link: `${SETTINGS_URL}/tasks`,
  },
  {
    name: "Accounts",
    icon: <ManageAccountsIcon />,
    link: `${SETTINGS_URL}/accounts`,
    adminOnly: true,
  },
  {
    name: "About",
    icon: <InfoIcon />,
    link: `${SETTINGS_URL}/about`,
  },
];

/**
 * Shows the list of settings next to the open page, or on its own page if there is not enough space.
 */
export const SettingsLayout = (): ReactElement => {
  const { pathname } = useLocation();
  const { isAdmin } = useAuth();
  const goBack = useGoBack(SETTINGS_URL);
  const showBoth = useMediaQuery<Theme>((theme) => theme.breakpoints.up("lg"));

  const pages = SettingsPages.filter((x) => !x.adminOnly || isAdmin);
  const isOverview = pathname.replace(/\/$/, "") === SETTINGS_URL;

  if (showBoth) {
    if (isOverview) {
      return <Navigate to={pages[0].link} replace />;
    }

    return (
      <Box display="flex" alignItems="flex-start">
        <Box sx={{ width: 230, flexShrink: 0, pt: "20px", pl: 1 }}>
          <SettingsMenu pages={pages} pathname={pathname} />
        </Box>
        <Box flexGrow={1} minWidth={0}>
          <Outlet />
        </Box>
      </Box>
    );
  }

  if (isOverview) {
    return (
      <Box sx={{ pt: "20px", px: 1, maxWidth: 600 }}>
        <SettingsMenu pages={pages} pathname={pathname} showArrow />
      </Box>
    );
  }

  return (
    <Box>
      {/* a full-width row is easier to tap than a small button */}
      <ListItemButton
        onClick={goBack}
        aria-label="Go back"
        sx={{
          minHeight: 56,
          px: "20px",
          gap: 1.5,
          bgcolor: "background.paper",
          borderBottom: 1,
          borderColor: "divider",
        }}
      >
        <ArrowBackIcon />
        <Typography fontSize="1.1rem" fontWeight={500}>
          Settings
        </Typography>
      </ListItemButton>
      <Outlet />
    </Box>
  );
};

interface SettingsMenuProps {
  pages: typeof SettingsPages;
  pathname: string;
  showArrow?: boolean;
}

const SettingsMenu = ({
  pages,
  pathname,
  showArrow = false,
}: SettingsMenuProps): ReactElement => (
  <Box component="nav" aria-label="Settings">
    <Typography variant="h5" px={2}>
      Settings
    </Typography>
    <List>
      {pages.map(({ name, icon, link }) => {
        const active = IsBelowUrl(pathname, link);
        return (
          <ListItem key={link} disablePadding sx={{ py: 0.3 }}>
            <ListItemButton
              component={Link}
              to={link}
              selected={active}
              aria-current={active ? "page" : undefined}
              sx={{
                minHeight: 48,
                borderRadius: "24px",
                "&.Mui-selected, &.Mui-selected:hover": {
                  bgcolor: "action.selected",
                },
              }}
            >
              <ListItemIcon sx={{ minWidth: 44 }}>{icon}</ListItemIcon>
              <ListItemText primary={name} />
              {showArrow && <ChevronRightIcon color="action" />}
            </ListItemButton>
          </ListItem>
        );
      })}
    </List>
  </Box>
);
