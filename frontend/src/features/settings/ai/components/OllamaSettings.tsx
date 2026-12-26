import type { ObjectSettingsDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";
import { SettingGroup } from "../../components/setting/SettingGroup";
import { SettingItem } from "../../components/setting/SettingItem";
import { OllamaModelLabel } from "./OllamaModelLabel";

const MODELS = [
  { model: "gemma2:2b", hint: "low resources" },
  { model: "gemma2:9b", hint: "recommended" },
  { model: "gemma2:27b", hint: "higher quality" },
];

interface OllamaSettingProps {
  settings: ObjectSettingsDTO[];
  isConfigured: boolean;
}

export const OllamaSetting: React.FC<OllamaSettingProps> = ({
  settings,
  isConfigured,
}) => {
  const model = settings.find((x) => x.key === "ai.ollama.model");
  const url = settings.find((x) => x.key === "ai.ollama.url");

  return (
    // only interesting until it is configured
    <SettingGroup title="Ollama settings" collapsible={isConfigured}>
      <SettingItem
        setting={url}
        type="string"
        label="Ollama Server URL"
        placeholder="http://host.docker.internal:11434"
        description="Must be reachable from the KapitelShelf backend."
      />
      <SettingItem
        setting={model}
        type="enum"
        label="Model"
        description="Select the AI model used for Ollama."
        options={MODELS.map((x) => ({
          value: x.model,
          label: <OllamaModelLabel {...x} />,
        }))}
      />
    </SettingGroup>
  );
};
