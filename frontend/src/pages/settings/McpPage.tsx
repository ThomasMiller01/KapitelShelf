import { Box, Typography } from "@mui/material";
import type { ReactElement } from "react";

import { AccessTokens } from "../../features/accounts";
import { useSettingsListPoller } from "../../features/settings";
import { McpSettings } from "../../features/settings/components/McpSettings";
import { useAuth } from "../../shared/hooks/useAuth";

export const McpPage = (): ReactElement => {
  const { isAdmin } = useAuth();
  const { data: settings } = useSettingsListPoller();

  return (
    <Box padding="20px" maxWidth="md">
      <Typography variant="h5">MCP</Typography>
      {isAdmin && <McpSettings settings={settings ?? []} />}
      <AccessTokens />
    </Box>
  );
};
