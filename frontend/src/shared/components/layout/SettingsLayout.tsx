import ArrowBackIcon from "@mui/icons-material/ArrowBack";
import AssignmentIcon from "@mui/icons-material/Assignment";
import BuildIcon from "@mui/icons-material/Build";
import ChevronRightIcon from "@mui/icons-material/ChevronRight";
import CloudIcon from "@mui/icons-material/Cloud";
import EditNoteIcon from "@mui/icons-material/EditNote";
import ExpandLessIcon from "@mui/icons-material/ExpandLess";
import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import InfoIcon from "@mui/icons-material/Info";
import ManageAccountsIcon from "@mui/icons-material/ManageAccounts";
import SmartToyIcon from "@mui/icons-material/SmartToy";
import TuneIcon from "@mui/icons-material/Tune";
import {
  Box,
  Collapse,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  type Theme,
  Typography,
  useMediaQuery,
} from "@mui/material";
import { type ReactElement, useState } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";

import { useAuth } from "../../hooks/useAuth";
import { useGoBack } from "../../hooks/useGoBack";
import { IsBelowUrl } from "../navigation/NavigationItems";

const SETTINGS_URL = "/settings";

interface SettingsPageItem {
  name: string;
  icon: ReactElement;
  link: string;
  adminOnly?: boolean;
}

const SettingsPages: SettingsPageItem[] = [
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
    name: "Tasks",
    icon: <AssignmentIcon />,
    link: `${SETTINGS_URL}/tasks`,
  },
];

const AdvancedSettingsPages: SettingsPageItem[] = [
  {
    name: "Cloud Storages",
    icon: <CloudIcon />,
    link: `${SETTINGS_URL}/cloudstorages`,
  },
  {
    name: "MCP",
    icon: <SmartToyIcon />,
    link: `${SETTINGS_URL}/mcp`,
  },
];

// shown after the advanced pages
const BottomSettingsPages: SettingsPageItem[] = [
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

const MenuButtonStyle = {
  minHeight: 48,
  borderRadius: "24px",
  "&.Mui-selected, &.Mui-selected:hover": {
    bgcolor: "action.selected",
  },
};

/**
 * Shows the list of settings next to the open page, or on its own page if there is not enough space.
 */
export const SettingsLayout = (): ReactElement => {
  const { pathname } = useLocation();
  const { isAdmin } = useAuth();
  const goBack = useGoBack(SETTINGS_URL);
  const showBoth = useMediaQuery<Theme>((theme) => theme.breakpoints.up("lg"));

  const isVisible = (x: SettingsPageItem): boolean => !x.adminOnly || isAdmin;
  const pages = SettingsPages.filter(isVisible);
  const bottomPages = BottomSettingsPages.filter(isVisible);
  const isOverview = pathname.replace(/\/$/, "") === SETTINGS_URL;

  if (showBoth) {
    if (isOverview) {
      return <Navigate to={pages[0].link} replace />;
    }

    return (
      <Box display="flex" alignItems="flex-start">
        <Box sx={{ width: 230, flexShrink: 0, pt: "20px", pl: 1 }}>
          <SettingsMenu
            pages={pages}
            bottomPages={bottomPages}
            pathname={pathname}
          />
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
        <SettingsMenu
          pages={pages}
          bottomPages={bottomPages}
          pathname={pathname}
          showArrow
        />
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
  pages: SettingsPageItem[];
  bottomPages: SettingsPageItem[];
  pathname: string;
  showArrow?: boolean;
}

const SettingsMenu = ({
  pages,
  bottomPages,
  pathname,
  showArrow = false,
}: SettingsMenuProps): ReactElement => (
  <Box component="nav" aria-label="Settings">
    <Typography variant="h5" px={2}>
      Settings
    </Typography>
    <List>
      {pages.map((page) => (
        <SettingsMenuItem
          key={page.link}
          page={page}
          pathname={pathname}
          showArrow={showArrow}
        />
      ))}
      <AdvancedSettingsMenu pathname={pathname} showArrow={showArrow} />
      {bottomPages.map((page) => (
        <SettingsMenuItem
          key={page.link}
          page={page}
          pathname={pathname}
          showArrow={showArrow}
        />
      ))}
    </List>
  </Box>
);

interface SettingsMenuItemProps {
  page: SettingsPageItem;
  pathname: string;
  showArrow: boolean;
}

const SettingsMenuItem = ({
  page: { name, icon, link },
  pathname,
  showArrow,
}: SettingsMenuItemProps): ReactElement => {
  const active = IsBelowUrl(pathname, link);

  return (
    <ListItem disablePadding sx={{ py: 0.3 }}>
      <ListItemButton
        component={Link}
        to={link}
        selected={active}
        aria-current={active ? "page" : undefined}
        sx={MenuButtonStyle}
      >
        <ListItemIcon sx={{ minWidth: 44 }}>{icon}</ListItemIcon>
        <ListItemText primary={name} />
        {showArrow && <ChevronRightIcon color="action" />}
      </ListItemButton>
    </ListItem>
  );
};

/**
 * Hides rarely used pages until they are needed.
 */
const AdvancedSettingsMenu = ({
  pathname,
  showArrow,
}: Omit<SettingsMenuItemProps, "page">): ReactElement => {
  // also show the open page, for example after a reload
  const [open, setOpen] = useState(
    AdvancedSettingsPages.some(({ link }) => IsBelowUrl(pathname, link)),
  );

  return (
    <>
      <ListItem disablePadding sx={{ py: 0.3 }}>
        <ListItemButton
          onClick={() => setOpen(!open)}
          aria-expanded={open}
          sx={MenuButtonStyle}
        >
          <ListItemIcon sx={{ minWidth: 44 }}>
            <BuildIcon />
          </ListItemIcon>
          <ListItemText primary="Advanced" />
          {open ? (
            <ExpandLessIcon color="action" />
          ) : (
            <ExpandMoreIcon color="action" />
          )}
        </ListItemButton>
      </ListItem>
      <Collapse component="li" in={open} unmountOnExit>
        <List disablePadding sx={{ pl: 2 }}>
          {AdvancedSettingsPages.map((page) => (
            <SettingsMenuItem
              key={page.link}
              page={page}
              pathname={pathname}
              showArrow={showArrow}
            />
          ))}
        </List>
      </Collapse>
    </>
  );
};
