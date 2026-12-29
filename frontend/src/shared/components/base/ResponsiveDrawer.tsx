import ChevronLeftIcon from "@mui/icons-material/ChevronLeft";
import MenuIcon from "@mui/icons-material/Menu";
import {
  AppBar,
  Box,
  Button,
  Divider,
  Drawer,
  IconButton,
  Stack,
  Toolbar,
} from "@mui/material";
import { styled } from "@mui/material/styles";
import type { ReactElement, ReactNode } from "react";

import { NavLink } from "react-router-dom";
import { useMobile } from "../../hooks/useMobile";
import {
  IsMobileApp,
  MOBILE_APP_BOTTOM_INSET,
  MOBILE_APP_TOP_INSET,
} from "../../utils/MobileUtils";
import FancyText from "../FancyText";

export const DRAWER_WIDTH = 280;
const COLLAPSED_DRAWER_WIDTH = 88;

const GetDrawerWidth = (open: boolean, collapsible: boolean): number => {
  if (open) {
    return DRAWER_WIDTH;
  }

  return collapsible ? COLLAPSED_DRAWER_WIDTH : 0;
};

const DrawerHeader = styled("div")(({ theme }) => ({
  display: "flex",
  alignItems: "center",
  justifyContent: "flex-end",
  padding: theme.spacing(0, 1),
  ...theme.mixins.toolbar,
}));

export interface ResponsiveDrawerProps {
  open: boolean;
  onClose: () => void;
  children: ReactNode;
  name?: string;
  logo?: string;
  actionLink?: string;
  actionText?: string;
  actionIcon?: ReactNode;
  disableMobileTopInset?: boolean;
  mobileOverride?: boolean;
  // stay visible as a narrow bar instead of hiding when closed, not on mobile
  collapsible?: boolean;
}

export const ResponsiveDrawer = ({
  open,
  onClose,
  children,
  name,
  logo,
  actionLink,
  actionText,
  actionIcon,
  disableMobileTopInset = false,
  mobileOverride,
  collapsible = false,
}: ResponsiveDrawerProps): ReactElement => {
  const { isMobile: detectedIsMobile } = useMobile();
  const isMobile = mobileOverride ?? detectedIsMobile;

  const canCollapse = collapsible && !isMobile;
  const isCollapsed = canCollapse && !open;
  const width = canCollapse ? GetDrawerWidth(open, true) : DRAWER_WIDTH;
  const collapseLabel = isCollapsed ? "Expand sidebar" : "Collapse sidebar";

  const desktopVariant = canCollapse ? "permanent" : "persistent";
  return (
    <Drawer
      variant={isMobile ? "temporary" : desktopVariant}
      anchor="left"
      open={open}
      onClose={isMobile ? onClose : undefined}
      slotProps={{
        paper: {
          elevation: 4,
        },
      }}
      sx={{
        width,
        flexShrink: 0,
        ...(canCollapse && {
          "&, & .MuiDrawer-paper": {
            overflowX: "hidden",
            transition: (theme) =>
              theme.transitions.create("width", {
                easing: theme.transitions.easing.sharp,
                duration: theme.transitions.duration.leavingScreen,
              }),
          },
        }),
        "& .MuiDrawer-paper": {
          width,
          boxSizing: "border-box",
          paddingTop:
            IsMobileApp() && !disableMobileTopInset ? MOBILE_APP_TOP_INSET : 0,
          paddingBottom: IsMobileApp() ? MOBILE_APP_BOTTOM_INSET : 0,
        },
      }}
    >
      <DrawerHeader
        sx={{
          justifyContent: isCollapsed ? "center" : "space-between",
        }}
      >
        {!isCollapsed && (logo || name) && (
          <Stack direction="row" spacing={1} alignItems="center">
            {logo && (
              <Box
                component="img"
                src={logo}
                alt="My Image"
                sx={{
                  width: 40,
                  objectFit: "cover",
                }}
              />
            )}
            {name && (
              <FancyText variant="h6" noWrap sx={{ width: "100%" }}>
                {name}
              </FancyText>
            )}
          </Stack>
        )}
        {actionLink && actionText && (
          <Button
            component={NavLink}
            to={actionLink}
            size="small"
            variant="text"
            startIcon={actionIcon}
            sx={{ ml: 1, color: "text.secondary" }}
          >
            {actionText}
          </Button>
        )}
        {!isMobile && (
          <IconButton
            onClick={onClose}
            aria-label={canCollapse ? collapseLabel : undefined}
          >
            {isCollapsed ? <MenuIcon /> : <ChevronLeftIcon />}
          </IconButton>
        )}
      </DrawerHeader>

      <Divider />
      {children}
    </Drawer>
  );
};

interface TopAppBarProps {
  open: boolean;
  toggle: () => void;
  children: ReactNode;
  disableMobileTopInset?: boolean;
  mobileOverride?: boolean;
  // the drawer is collapsible and has its own button to open it
  collapsible?: boolean;
}

export const ResponsiveDrawerAppBar = ({
  open,
  toggle,
  children,
  disableMobileTopInset = false,
  mobileOverride,
  collapsible = false,
}: TopAppBarProps): ReactElement => {
  const { isMobile: detectedIsMobile } = useMobile();
  const isMobile = mobileOverride ?? detectedIsMobile;
  const drawerWidth = isMobile ? 0 : GetDrawerWidth(open, collapsible);

  return (
    <AppBar
      position="fixed"
      sx={{
        zIndex: (theme) => theme.zIndex.drawer + (isMobile ? 0 : 1), // keep AppBar above Sidebar (removes elevation of Sidebar next to AppBar)
        width: `calc(100% - ${drawerWidth}px)`,
        ml: `${drawerWidth}px`,
        bgcolor: "background.paper",
        paddingTop:
          IsMobileApp() && !disableMobileTopInset ? MOBILE_APP_TOP_INSET : 0,
        paddingRight: "0 !important",
        transition: (theme) =>
          theme.transitions.create(["margin", "width"], {
            easing: theme.transitions.easing.sharp,
            duration: theme.transitions.duration.leavingScreen,
          }),
      }}
    >
      <Toolbar>
        {!collapsible && (
          <IconButton
            edge="start"
            onClick={toggle}
            sx={{ mr: 2, ...(open && !isMobile && { display: "none" }) }}
          >
            <MenuIcon
              sx={(theme) => ({
                color: theme.palette.text.primary,
              })}
            />
          </IconButton>
        )}
        {children}
      </Toolbar>
    </AppBar>
  );
};
