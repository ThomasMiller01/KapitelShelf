import { Box, Typography } from "@mui/material";
import { type ReactElement } from "react";

import { Watchlist } from "../features/watchlist";
import { WatchlistRefresh } from "../features/watchlist/components/WatchlistRefresh";
import { useMobile } from "../shared/hooks/useMobile";

export const WatchlistPage = (): ReactElement => {
  const { isMobile } = useMobile();
  return (
    <Box padding={isMobile ? "10px" : "20px"}>
      <Box display="flex" alignItems="center" justifyContent="space-between">
        <Typography variant="h5">Watchlist</Typography>
        <WatchlistRefresh />
      </Box>
      <Watchlist />
    </Box>
  );
};
