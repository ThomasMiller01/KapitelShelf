import AddIcon from "@mui/icons-material/Add";
import DeleteIcon from "@mui/icons-material/Delete";
import {
  Box,
  Button,
  Divider,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { AccessTokenDTO } from "../../../lib/api/KapitelShelf.Api/api";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { useApi } from "../../../shared/contexts/ApiProvider";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import { useSettingsList } from "../../settings/hooks/api/useSettingsList";
import {
  useAccessTokensList,
  useRevokeAccessToken,
} from "../hooks/api/useAccessTokens";
import { AccessTokenScopeLabel } from "../utils/AccessTokenUtils";
import { CreateAccessTokenDialog } from "./dialogs/CreateAccessTokenDialog";

export const AccessTokens = (): ReactElement => {
  const { basePath } = useApi();
  const { data: tokens, isError } = useAccessTokensList();
  const { data: settings } = useSettingsList();
  const { mutate: revoke } = useRevokeAccessToken();

  const [createOpen, setCreateOpen] = useState(false);
  const [revoking, setRevoking] = useState<AccessTokenDTO | null>(null);

  const isTurnedOff =
    settings?.find((x) => x.key === "mcp.enabled")?.value === false;

  return (
    <>
      <Paper variant="outlined" sx={{ my: 2 }}>
        <Box sx={{ px: 2, py: 1.5 }}>
          <Typography variant="h6">Access tokens</Typography>
          <Typography variant="body2" color="text.secondary">
            Connect AI assistants such as Claude Code or Codex to your library
            through MCP.
          </Typography>
          {isTurnedOff && (
            <Typography variant="body2" color="warning.main">
              The MCP server is turned off. An administrator has to turn it on
              before assistants can connect.
            </Typography>
          )}
          {isError && (
            <Typography variant="body2" color="error">
              The access tokens could not be loaded.
            </Typography>
          )}
        </Box>
        <Divider />
        <Stack divider={<Divider />}>
          {tokens?.map((token) => (
            <Stack
              key={token.id}
              direction="row"
              spacing={2}
              alignItems="center"
              justifyContent="space-between"
              sx={{ px: 2, py: 1 }}
            >
              <Box sx={{ minWidth: 0, overflowWrap: "anywhere" }}>
                <Typography variant="body2">{token.name}</Typography>
                <Typography variant="caption" color="text.secondary">
                  {AccessTokenScopeLabel(token.scope)} • Created{" "}
                  {FormatTime(token.createdAt, "date")}
                </Typography>
              </Box>
              <IconButtonWithTooltip
                tooltip="Revoke"
                aria-label={`Revoke ${token.name}`}
                onClick={() => setRevoking(token)}
              >
                <DeleteIcon />
              </IconButtonWithTooltip>
            </Stack>
          ))}
        </Stack>
        {tokens && tokens.length > 0 && <Divider />}
        <Stack direction="row" justifyContent="end" sx={{ px: 2, py: 1.5 }}>
          <Button
            variant="outlined"
            startIcon={<AddIcon />}
            onClick={() => setCreateOpen(true)}
            size="small"
          >
            Create token
          </Button>
        </Stack>
      </Paper>
      {createOpen && (
        <CreateAccessTokenDialog
          serverUrl={`${basePath.replace(/\/+$/, "")}/mcp`}
          onClose={() => setCreateOpen(false)}
        />
      )}
      <ConfirmDialog
        open={revoking !== null}
        title="Confirm to revoke this token"
        description="Assistants that use this token can no longer connect. This action cannot be undone."
        confirmText="Revoke"
        onCancel={() => setRevoking(null)}
        onConfirm={() => {
          revoke(revoking?.id ?? "");
          setRevoking(null);
        }}
      />
    </>
  );
};
