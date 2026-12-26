import type { ObjectSettingsDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";
import { SettingItem } from "../../components/setting/SettingItem";

interface AiFeaturesSelectionProps {
  settings: ObjectSettingsDTO[];
  aiConfigured: boolean;
}

export const AiFeaturesSelection: React.FC<AiFeaturesSelectionProps> = ({
  settings,
  aiConfigured,
}) => {
  const features = settings.find((x) => x.key === "ai.enabled.features");

  return (
    <SettingItem
      setting={features}
      enabled={aiConfigured}
      type="list{string}-as-boolean"
      label="AI Features"
      options={[
        {
          value: "BookImportMetadataGeneration",
          label: "Import Metadata Generation",
          description:
            "Automatically generate metadata for imported books using AI.",
        },
      ]}
    />
  );
};
