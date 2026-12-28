import { Box, Typography } from "@mui/material";
import { type ReactElement } from "react";

import {
  AiSettings,
  CloudStorageSettings,
  MobileSettings,
  useSettingsListPoller,
} from "../../features/settings";
import { DictionarySettings } from "../../features/settings/components/DictionarySettings";
import { MetadataSettings } from "../../features/settings/components/MetadataSettings";
import { TranslationSettings } from "../../features/settings/components/TranslationSettings";
import { WatchlistSettings } from "../../features/settings/components/WatchlistSettings";
import { IsMobileApp } from "../../shared/utils/MobileUtils";

export const SettingsPage = (): ReactElement => {
  const { data: settings } = useSettingsListPoller();

  return (
    <Box padding="20px" maxWidth="md">
      <Typography variant="h5">Settings</Typography>
      {IsMobileApp() && <MobileSettings />}
      <WatchlistSettings settings={settings ?? []} />
      <MetadataSettings settings={settings ?? []} />
      <CloudStorageSettings settings={settings ?? []} />
      <TranslationSettings />
      <DictionarySettings />
      <AiSettings settings={settings ?? []} />
    </Box>
  );
};
