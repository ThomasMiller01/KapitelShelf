import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import { Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";

interface SettingWarningProps {
  children: string;
}

export const SettingWarning = ({
  children,
}: SettingWarningProps): ReactElement => (
  <Stack direction="row" spacing={0.75} alignItems="center" color="warning.main">
    <WarningAmberIcon fontSize="small" />
    <Typography variant="body2">{children}</Typography>
  </Stack>
);
