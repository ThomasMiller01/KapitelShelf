import { Box, Stack, Typography } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

interface SettingRowProps {
  label: string;
  description?: ReactNode;
  // shown below the description, e.g. a warning
  details?: ReactNode;
  enabled?: boolean;
  // wide controls are moved below the text on small screens
  wideControl?: boolean;
  // the control of the setting
  children?: ReactNode;
}

export const SettingRow = ({
  label,
  description,
  details,
  enabled = true,
  wideControl = false,
  children,
}: SettingRowProps): ReactElement => (
  <Stack
    direction={wideControl ? { xs: "column", sm: "row" } : "row"}
    alignItems={wideControl ? { xs: "stretch", sm: "center" } : "center"}
    justifyContent="space-between"
    gap={{ xs: 1.5, sm: 3 }}
    sx={{ px: 2, py: 1 }}
  >
    <Box sx={{ minWidth: 0 }}>
      <Typography color={enabled ? "text.primary" : "text.disabled"}>
        {label}
      </Typography>
      {description && (
        <Typography
          variant="body2"
          color={enabled ? "text.secondary" : "text.disabled"}
        >
          {description}
        </Typography>
      )}
      {details && <Box sx={{ mt: 0.75 }}>{details}</Box>}
    </Box>
    {children && (
      <Box
        sx={{
          flexShrink: 0,
          width: wideControl ? { xs: "100%", sm: 280 } : undefined,
        }}
      >
        {children}
      </Box>
    )}
  </Stack>
);
