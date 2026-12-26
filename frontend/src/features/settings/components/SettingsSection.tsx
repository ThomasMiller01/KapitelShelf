import { Box, Chip, Divider, Paper, Stack, Typography } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

interface SettingsSectionProps {
  title: string;
  description?: string;
  // not shown until the status is loaded
  status?: { label: string; active: boolean };
  children?: ReactNode;
}

export const SettingsSection = ({
  title,
  description,
  status,
  children,
}: SettingsSectionProps): ReactElement => (
  <Paper variant="outlined" sx={{ my: 2, py: 1.5 }}>
    <Box sx={{ px: 2, pb: children ? 1.5 : 0 }}>
      <Stack direction="row" spacing={1.5} alignItems="center">
        <Typography variant="h6">{title}</Typography>
        {status && (
          <Chip
            label={status.label}
            color={status.active ? "success" : "warning"}
            variant="outlined"
            size="small"
          />
        )}
      </Stack>
      {description && (
        <Typography variant="body2" color="text.secondary">
          {description}
        </Typography>
      )}
    </Box>
    {/* unavailable services have no settings to separate */}
    {children && <Divider sx={{ mb: 1 }} />}
    {children}
  </Paper>
);
