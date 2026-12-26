import type { ReactElement } from "react";

import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api";
import { SettingItem } from "./setting/SettingItem";
import { SettingsSection } from "./SettingsSection";

export const WatchlistSettings = ({
  settings,
}: {
  settings: ObjectSettingsDTO[];
}): ReactElement => {
  const automaticUpdates = settings.find(
    (setting) => setting.key === "watchlist.automatic-updates",
  );

  return (
    <SettingsSection title="Watchlist">
      <SettingItem
        setting={automaticUpdates}
        type="boolean"
        label="Automatic watchlist updates"
        description="Check for new volumes in small batches throughout the day."
      />
    </SettingsSection>
  );
};
