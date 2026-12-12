import { Stack, Typography } from "@mui/material";
import React from "react";

import { ResponsiveDrawerAppBar } from "../../../shared/components/base/ResponsiveDrawer";
import { Settings } from "./settings/Settings";

interface ToolbarProps {
  title: string;
  subtitle?: string;
  isCompactLayout: boolean;
  sidebarOpen: boolean;
  openSidebar: () => void;
}

export const Toolbar: React.FC<ToolbarProps> = ({
  title,
  subtitle,
  isCompactLayout,
  sidebarOpen,
  openSidebar,
}) => (
    <ResponsiveDrawerAppBar
      open={sidebarOpen}
      toggle={openSidebar}
      disableMobileTopInset
      mobileOverride={isCompactLayout}
    >
      <Stack direction="row" alignItems="center" flex={1} minWidth={0}>
        <Stack
          direction={isCompactLayout ? "row" : { sm: "column", md: "row" }}
          spacing={1}
          alignItems={
            isCompactLayout ? "center" : { sm: "stretch", md: "baseline" }
          }
          flex={1}
          minWidth={0}
          overflow="hidden"
        >
          <Typography
            variant="h6"
            noWrap
            component="div"
            pr={isCompactLayout ? 0 : 1}
            minWidth={0}
            color="textPrimary"
            textAlign="left"
          >
            {title}
          </Typography>
          <Typography
            variant="body2"
            color="text.secondary"
            noWrap
            component="div"
          >
            {subtitle}
          </Typography>
        </Stack>
        <Settings />
      </Stack>
    </ResponsiveDrawerAppBar>
  );
