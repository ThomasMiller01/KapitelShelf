import EditIcon from "@mui/icons-material/Edit";
import type { ReactElement } from "react";

import { Box } from "@mui/material";
import { NavLink } from "react-router-dom";
import { LibraryViewSwitch, useLibraryView } from "../features/library";
import { SeriesList } from "../features/series";
import { FloatingButtonWithTooltip } from "../shared/components/base/FloatingButtonWithTooltip";
import { BOTTOM_NAVIGATION_HEIGHT } from "../shared/components/navigation/BottomNavigation";
import { useMobile } from "../shared/hooks/useMobile";
import { IsMobileApp } from "../shared/utils/MobileUtils";

const LibraryPage = (): ReactElement => {
  const { isMobile } = useMobile();
  const { withView } = useLibraryView();
  return (
    <Box>
      <Box px="24px" pt="24px">
        <LibraryViewSwitch />
      </Box>
      <SeriesList />
      <FloatingButtonWithTooltip
        component={NavLink}
        to={withView("/settings/manage-library")}
        tooltip="Manage your Library"
        size={isMobile ? "medium" : "large"}
        sx={{
          position: "fixed",
          right: 24,
          bottom:
            24 +
            (IsMobileApp() ? 10 : 0) +
            (isMobile ? BOTTOM_NAVIGATION_HEIGHT : 0),
          zIndex: (theme) => theme.zIndex.modal + 1,
        }}
      >
        <EditIcon />
      </FloatingButtonWithTooltip>
    </Box>
  );
};

export default LibraryPage;
