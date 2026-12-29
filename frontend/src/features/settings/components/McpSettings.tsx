import type { ReactElement } from "react";

import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api";
import { SettingItem } from "./setting/SettingItem";
import { SettingsSection } from "./SettingsSection";

export const McpSettings = ({
  settings,
}: {
  settings: ObjectSettingsDTO[];
}): ReactElement => (
  <SettingsSection title="MCP Server">
    <SettingItem
      setting={settings.find((setting) => setting.key === "mcp.enabled")}
      type="boolean"
      label="Enable MCP server"
      description="Let users connect AI assistants with an access token. Library data is sent to the AI provider of the user."
    />
  </SettingsSection>
);
