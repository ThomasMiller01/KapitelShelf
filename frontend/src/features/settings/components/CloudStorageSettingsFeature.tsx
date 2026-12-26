import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import { SettingItem } from "./setting/SettingItem";
import { SettingWarning } from "./setting/SettingWarning";
import { SettingsSection } from "./SettingsSection";

interface CloudStorageSettingsProps {
  settings: ObjectSettingsDTO[];
}

export const CloudStorageSettings: React.FC<CloudStorageSettingsProps> = ({
  settings,
}) => {
  const experimentalBisync = settings.find(
    (x) => x.key === "cloudstorage.rclone.experimental-bisync",
  );

  return (
    <SettingsSection title="Cloud Storage">
      <SettingItem
        setting={experimentalBisync}
        type="boolean"
        label="Enable rclone bisync"
        description="Allows two-way synchronization."
        details={
          <SettingWarning>
            This command is experimental, use with caution.
          </SettingWarning>
        }
      />
    </SettingsSection>
  );
};
