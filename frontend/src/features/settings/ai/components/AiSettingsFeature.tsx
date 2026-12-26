import type { ObjectSettingsDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";
import { SettingsSection } from "../../components/SettingsSection";
import { AiFeaturesSelection } from "./AiFeaturesSelection";
import { AiProviderSetting } from "./AiProviderSetting";
import { OllamaSetting } from "./OllamaSettings";

interface AiSettingsProps {
  settings: ObjectSettingsDTO[];
}

export const AiSettings: React.FC<AiSettingsProps> = ({ settings }) => {
  const provider = settings.find((x) => x.key === "ai.provider");
  const providerConfigured = settings.find(
    (x) => x.key === "ai.provider.configured",
  );

  const isConfigured = Boolean(providerConfigured?.value);
  const isEnabled = provider !== undefined && provider.value !== "None";

  return (
    <SettingsSection
      title="AI"
      // disabling the ai features is not a missing configuration
      status={
        providerConfigured
          ? {
              label: isConfigured ? "Configured" : "Not Configured",
              active: isConfigured,
            }
          : undefined
      }
    >
      <AiProviderSetting provider={provider} />
      {provider?.value === "Ollama" && (
        <OllamaSetting settings={settings} isConfigured={isConfigured} />
      )}
      {isEnabled && (
        <AiFeaturesSelection settings={settings} aiConfigured={isConfigured} />
      )}
    </SettingsSection>
  );
};
