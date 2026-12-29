import {
  BottomNavigationAction,
  GlobalStyles,
  BottomNavigation as MuiBottomNavigation,
  Paper,
} from "@mui/material";
import type { ReactElement } from "react";
import { Link, useLocation } from "react-router-dom";

import { IsMobileApp, MOBILE_APP_BOTTOM_INSET } from "../../utils/MobileUtils";
import { BottomNavigationItems } from "./NavigationItems";

export const BOTTOM_NAVIGATION_HEIGHT = 64;

/**
 * The navigation on small screens.
 */
export const BottomNavigation = (): ReactElement => {
  const { pathname } = useLocation();
  const active = BottomNavigationItems.find((x) => x.isActive(pathname));

  return (
    <Paper
      component="nav"
      square
      elevation={8}
      sx={{
        position: "fixed",
        bottom: 0,
        left: 0,
        right: 0,
        zIndex: "appBar",
        pb: IsMobileApp() ? MOBILE_APP_BOTTOM_INSET : 0,
      }}
    >
      {/* show notifications above the navigation */}
      <GlobalStyles
        styles={{
          ".notistack-SnackbarContainer": {
            marginBottom: BOTTOM_NAVIGATION_HEIGHT,
          },
        }}
      />
      <MuiBottomNavigation
        showLabels
        value={active?.link ?? false}
        sx={{ height: BOTTOM_NAVIGATION_HEIGHT, bgcolor: "transparent" }}
      >
        {BottomNavigationItems.map(({ name, icon, link }) => (
          <BottomNavigationAction
            key={link}
            component={Link}
            to={link}
            value={link}
            label={name}
            icon={icon}
            aria-current={link === active?.link ? "page" : undefined}
            sx={{ minWidth: 0 }}
          />
        ))}
      </MuiBottomNavigation>
    </Paper>
  );
};
