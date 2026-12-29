import type { ReactElement } from "react";

import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api";
import { SettingItem } from "./setting/SettingItem";
import { SettingWarning } from "./setting/SettingWarning";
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
    <SettingItem
      setting={settings.find((setting) => setting.key === "mcp.allow-deletes")}
      type="boolean"
      label="Allow deleting"
      description="Let AI assistants with read and write access delete books, their files, and other data. They have to ask the user first."
      details={
        <SettingWarning>
          This is risky. Deleted books and files cannot be restored.
        </SettingWarning>
      }
      confirmEnable={{
        title: "Allow deleting?",
        description:
          "AI assistants can make mistakes, and KapitelShelf cannot always check whether they really asked the user. Deleted books and files are gone for all profiles and cannot be restored. Create a backup first, and turn this off again when you are done.",
        confirmText: "Allow deleting",
      }}
      enabled={
        settings.find((setting) => setting.key === "mcp.enabled")?.value ===
        true
      }
    />
  </SettingsSection>
);
