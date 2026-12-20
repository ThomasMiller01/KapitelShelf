import { Divider, Paper, Typography } from "@mui/material";
import type { ReactElement } from "react";

import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api";
import { SettingItem } from "./SettingItem";

export const WatchlistSettings = ({
  settings,
}: {
  settings: ObjectSettingsDTO[];
}): ReactElement => {
  const automaticUpdates = settings.find(
    (setting) => setting.key === "watchlist.automatic-updates",
  );

  return (
    <Paper sx={{ my: 2, py: 1.2, px: 2 }}>
      <Typography variant="h6">Watchlist</Typography>
      <Divider sx={{ mb: 2 }} />
      <SettingItem
        setting={automaticUpdates}
        type="boolean"
        label="Automatic watchlist updates"
        description="Check for new volumes in small batches throughout the day."
      />
    </Paper>
  );
};
