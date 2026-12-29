import { Box, Toolbar } from "@mui/material";
import type { ReactElement } from "react";
import { Outlet } from "react-router-dom";

import { useMobile } from "../../hooks/useMobile";
import { useResponsiveDrawer } from "../../hooks/useResponsiveDrawer";
import {
  IsMobileApp,
  MOBILE_APP_BOTTOM_INSET,
  MOBILE_APP_TOP_INSET,
} from "../../utils/MobileUtils";
import { AppBar } from "../AppBar";
import {
  BOTTOM_NAVIGATION_HEIGHT,
  BottomNavigation,
} from "../navigation/BottomNavigation";
import { Sidebar } from "../navigation/Sidebar";

interface MainLayoutProps {
  minimal?: boolean;
  disableMobileTopInset?: boolean;
}

export const MainLayout: React.FC<MainLayoutProps> = ({
  minimal = false,
  disableMobileTopInset = false,
}) => {
  const { isMobile } = useMobile();
  const [open, toggleDrawer] = useResponsiveDrawer();

  if (minimal) {
    return (
      <MainLayoutWrapper disableMobileTopInset={disableMobileTopInset}>
        <Outlet />
      </MainLayoutWrapper>
    );
  }

  return (
    <MainLayoutWrapper disableMobileTopInset={disableMobileTopInset}>
      {isMobile ? (
        <BottomNavigation />
      ) : (
        <Sidebar open={open} onClose={toggleDrawer} />
      )}
      <AppBar open={open} toggle={toggleDrawer} />
      <Box
        component="main"
        sx={{
          flexGrow: 1,
          minWidth: 0,
          pb: isMobile ? `${BOTTOM_NAVIGATION_HEIGHT}px` : 0,
        }}
      >
        <Toolbar />
        <Outlet />
      </Box>
    </MainLayoutWrapper>
  );
};

interface MainLayoutWrapperProps {
  children: ReactElement | ReactElement[];
  disableMobileTopInset?: boolean;
}

const MainLayoutWrapper: React.FC<MainLayoutWrapperProps> = ({
  children,
  disableMobileTopInset = false,
}) => {
  return (
    <Box
      sx={{
        display: "flex",
        minWidth: 0,
        paddingTop:
          IsMobileApp() && !disableMobileTopInset ? MOBILE_APP_TOP_INSET : 0,
        paddingBottom: IsMobileApp() ? MOBILE_APP_BOTTOM_INSET : 0,
      }}
    >
      {children}
    </Box>
  );
};
