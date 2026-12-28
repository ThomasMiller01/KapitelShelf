import AssignmentIcon from "@mui/icons-material/Assignment";
import CloudIcon from "@mui/icons-material/Cloud";
import CloudQueueIcon from "@mui/icons-material/CloudQueue";
import DevicesIcon from "@mui/icons-material/Devices";
import EditNoteIcon from "@mui/icons-material/EditNote";
import HomeIcon from "@mui/icons-material/Home";
import LibraryBooksIcon from "@mui/icons-material/LibraryBooks";
import ManageAccountsIcon from "@mui/icons-material/ManageAccounts";
import SettingsIcon from "@mui/icons-material/Settings";
import ShelvesIcon from "@mui/icons-material/Shelves";
import TrackChangesIcon from "@mui/icons-material/TrackChanges";
import TuneIcon from "@mui/icons-material/Tune";
import type { SxProps, Theme } from "@mui/material";
import {
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Stack,
} from "@mui/material";
import type { ReactElement, ReactNode } from "react";
import React from "react";
import { NavLink, useLocation } from "react-router-dom";

import { useVersion } from "../hooks/api/useVersion";
import { useAuth } from "../hooks/useAuth";
import { useMobile } from "../hooks/useMobile";
import { ResponsiveDrawer } from "./base/ResponsiveDrawer";

interface SidebarProps {
  open: boolean;
  onClose: () => void;
}

export const Sidebar = ({ open, onClose }: SidebarProps): ReactElement => {
  const { APP_VERSION, BACKEND_VERSION } = useVersion();
  const { isMobile } = useMobile();
  const { isAdmin } = useAuth();

  return (
    <ResponsiveDrawer
      open={open}
      onClose={onClose}
      name="KapitelShelf"
      logo="/logo.png"
    >
      <Stack justifyContent="space-between" height="100%">
        <List>
          <SidebarLinkItem
            name="Home"
            icon={<HomeIcon />}
            link="/"
            onClose={isMobile ? onClose : undefined}
          />
          <SidebarLinkItem
            name="Library"
            icon={<LibraryBooksIcon />}
            link="/library"
            onClose={isMobile ? onClose : undefined}
            showChildrenAlways={false}
          >
            <SidebarLinkItem
              name="Shelves"
              icon={<ShelvesIcon />}
              link="/library/shelves"
              onClose={isMobile ? onClose : undefined}
              nestingLevel={1}
            />
            <SidebarLinkItem
              name="Watchlist"
              icon={<TrackChangesIcon />}
              link="/watchlist"
              onClose={isMobile ? onClose : undefined}
              nestingLevel={1}
            />
          </SidebarLinkItem>
          <SidebarLinkItem
            name="Settings"
            icon={<SettingsIcon />}
            // open the first entry below, which depends on the permissions
            link={isAdmin ? "/settings" : "/settings/tasks"}
            onClose={isMobile ? onClose : undefined}
            showChildrenAlways={false}
            highlightActive={false}
          >
            {isAdmin && (
              <SidebarLinkItem
                name="General"
                icon={<TuneIcon />}
                link="/settings"
                onClose={isMobile ? onClose : undefined}
                activeOnExactMatch
                nestingLevel={1}
              />
            )}
            <SidebarLinkItem
              name="Tasks"
              icon={<AssignmentIcon />}
              link="/settings/tasks"
              onClose={isMobile ? onClose : undefined}
              nestingLevel={1}
            />
            <SidebarLinkItem
              name="Cloud Storages"
              icon={<CloudIcon />}
              link="/settings/cloudstorages"
              onClose={isMobile ? onClose : undefined}
              nestingLevel={1}
            />
            <SidebarLinkItem
              name="Manage Library"
              icon={<EditNoteIcon />}
              link="/settings/manage-library"
              onClose={isMobile ? onClose : undefined}
              nestingLevel={1}
            />
            {isAdmin && (
              <SidebarLinkItem
                name="Accounts"
                icon={<ManageAccountsIcon />}
                link="/settings/accounts"
                onClose={isMobile ? onClose : undefined}
                nestingLevel={1}
              />
            )}
          </SidebarLinkItem>
        </List>
        <List>
          <SidebarTextItem
            name={`Frontend v${APP_VERSION}`}
            icon={<DevicesIcon />}
            small
          />
          <SidebarTextItem
            name={`Backend v${BACKEND_VERSION}`}
            icon={<CloudQueueIcon />}
            small
          />
        </List>
      </Stack>
    </ResponsiveDrawer>
  );
};

interface SidebarItemProps {
  name: string;
  icon?: ReactNode;
}

interface InternalSidebarItemProps {
  small?: boolean;
  children: ReactNode;
  sx?: SxProps<Theme>;
}

const SidebarItem = ({
  small = false,
  children,
  sx,
}: InternalSidebarItemProps): ReactElement => (
  <ListItem dense={small} sx={{ padding: "4px 10px", ...sx }}>
    {children}
  </ListItem>
);

interface SidebarLinkItemProps extends SidebarItemProps {
  link: string;
  onClose?: () => void;
  children?: ReactNode;
  nestingLevel?: number;
  showChildrenAlways?: boolean;
  activeOnExactMatch?: boolean;
  highlightActive?: boolean;
}

const SidebarLinkItem = ({
  name,
  icon,
  link,
  onClose = undefined,
  children,
  nestingLevel = 0,
  activeOnExactMatch = false,
  highlightActive = true,
  showChildrenAlways = true,
}: SidebarLinkItemProps): ReactElement => {
  const { pathname } = useLocation();
  const childLinks: string[] = React.Children.toArray(children)
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    .map((child: any) => child.props.link)
    .filter(Boolean);

  const isChildActive = childLinks.some((childLink) =>
    pathname.startsWith(childLink),
  );
  const shouldShowChildren = pathname.startsWith(link) || isChildActive;

  return (
    <>
      <SidebarItem
        sx={{
          pl: 1.2 + 2.2 * nestingLevel,
        }}
      >
        <ListItemButton
          component={NavLink}
          to={link}
          onClick={onClose}
          end={activeOnExactMatch}
          sx={{
            borderRadius: "20px",
            "&.active": {
              // only highlight the child, if its link starts with this link
              backgroundColor:
                highlightActive && !isChildActive
                  ? "action.selected"
                  : undefined,
            },
          }}
        >
          <ListItemIcon>{icon}</ListItemIcon>
          <ListItemText
            primary={name}
            sx={{ margin: nestingLevel === 0 ? "4px" : "0" }}
          />
        </ListItemButton>
      </SidebarItem>
      {((children && shouldShowChildren) || showChildrenAlways) && (
        <List sx={{ padding: "0" }}>{children}</List>
      )}
    </>
  );
};

interface SidebarTextItemProps extends SidebarItemProps {
  small?: boolean;
}

const SidebarTextItem = ({
  name,
  icon,
  small = false,
}: SidebarTextItemProps): ReactElement => (
  <SidebarItem
    small={small}
    sx={{
      padding: small ? "0px 16px" : "8px 16px",
      margin: small ? "0" : "4px",
    }}
  >
    {icon && (
      <ListItemIcon sx={{ minWidth: "40px", "& svg": { fontSize: "1.4rem" } }}>
        {icon}
      </ListItemIcon>
    )}
    <ListItemText primary={name} />
  </SidebarItem>
);
