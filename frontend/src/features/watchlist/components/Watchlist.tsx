import { Box, Divider, Grid, Paper, Stack, Typography } from "@mui/material";

import type { WatchlistDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { NoItemsFoundCard } from "../../../shared/components/base/feedback/NoItemsFoundCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useMobile } from "../../../shared/hooks/useMobile";
import { useWatchlist } from "../hooks/api/useWatchlist";
import { SplitByReleaseWindow } from "../utils/WatchlistUtils";
import { WatchlistDetails } from "./WatchlistDetails";

const Watchlist: React.FC = () => {
  const { data, isLoading, isError, refetch } = useWatchlist();

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Watchlist" small />;
  }

  if (isError && data === undefined) {
    return <RequestErrorCard useImage itemName="Watchlist" onRetry={refetch} />;
  }

  if (data === undefined || data === null || data.length === 0) {
    return (
      <NoItemsFoundCard
        useImage
        itemName="Series on your Watchlist"
        extraSmall
      />
    );
  }

  const { arrivingSoon, comingUp, later, unannounced } =
    SplitByReleaseWindow(data);

  return (
    <Box>
      <WatchtlistCategory
        label="Arriving Soon"
        description="next 7 days"
        watchlists={arrivingSoon}
      />
      <WatchtlistCategory
        label="Coming Up"
        description="next 30 days"
        watchlists={comingUp}
      />
      <WatchtlistCategory
        label="Further Ahead"
        description="patience required"
        watchlists={later}
      />
      {unannounced.length > 0 && (
        <WatchtlistCategory
          label="Not yet announced"
          description="there's always hope"
          watchlists={unannounced}
        />
      )}
    </Box>
  );
};

interface WatchlistReleaseTimeCategoryProps {
  label: string;
  description?: string;
  watchlists: WatchlistDTO[];
}

const WatchtlistCategory: React.FC<WatchlistReleaseTimeCategoryProps> = ({
  label,
  description,
  watchlists,
}) => {
  const { isMobile } = useMobile();

  return (
    <Paper sx={{ my: 2, mb: 3, py: 1.5, px: isMobile ? "10px" : 2, pb: 2 }}>
      <Stack direction="row" spacing={1} alignItems="baseline" mb="5px">
        <Typography variant="h6">{label}</Typography>
        {description && (
          <Typography variant="body2" color="text.secondary">
            {description}
          </Typography>
        )}
      </Stack>
      <Divider sx={{ mb: 2 }} />
      <Grid
        container
        rowSpacing={isMobile ? 2 : 4}
        columnSpacing={isMobile ? 2 : 6}
      >
        {watchlists.map((watchlist) => (
          <Grid key={watchlist.id}>
            <WatchlistDetails watchlist={watchlist} />
          </Grid>
        ))}
      </Grid>
      {watchlists.length === 0 && (
        <Typography variant="body2" color="text.secondary" mt={-0.5}>
          No releases announced.
        </Typography>
      )}
    </Paper>
  );
};

export default Watchlist;
