import { ChangeApiUrlButton } from "../../../shared/components/mobile/ChangeApiUrlButton";
import { SettingRow } from "./setting/SettingRow";
import { SettingsSection } from "./SettingsSection";

export const MobileSettings: React.FC = () => (
  <SettingsSection title="Mobile">
    <SettingRow
      label="API URL"
      description="Connect the app to a different KapitelShelf server."
    >
      <ChangeApiUrlButton size="small" confirm />
    </SettingRow>
  </SettingsSection>
);
