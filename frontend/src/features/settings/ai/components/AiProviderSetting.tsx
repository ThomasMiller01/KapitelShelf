import { Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";
import { SiOllama } from "react-icons/si";

import type { ObjectSettingsDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";
import { SettingItem } from "../../components/setting/SettingItem";

interface AiProviderSettingProps {
  provider: ObjectSettingsDTO | undefined;
}

export const AiProviderSetting = ({
  provider,
}: AiProviderSettingProps): ReactElement => (
  <SettingItem
    setting={provider}
    type="enum"
    label="AI Provider"
    description="Select which AI provider should be used for AI-powered features."
    options={[
      { label: "Disable AI features", value: "None" },
      {
        label: (
          <Stack direction="row" spacing={1} alignItems="center">
            <SiOllama fontSize="1.2rem" />
            <Typography>Ollama</Typography>
          </Stack>
        ),
        value: "Ollama",
      },
    ]}
  />
);
