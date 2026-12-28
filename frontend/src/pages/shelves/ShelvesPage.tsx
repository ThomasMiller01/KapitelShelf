import { Box } from "@mui/material";
import type { ReactElement } from "react";

import { ShelvesList } from "../../features/shelves";
import { useMobile } from "../../shared/hooks/useMobile";

export const ShelvesPage = (): ReactElement => {
  const { isMobile } = useMobile();
  return (
    <Box padding={isMobile ? "10px" : "20px"}>
      <ShelvesList />
    </Box>
  );
};
