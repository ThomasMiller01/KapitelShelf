import { Divider, Paper, Typography } from "@mui/material";

import { ChangeApiUrlButton } from "../../../shared/components/mobile/ChangeApiUrlButton";

export const MobileSettings: React.FC = () => (
  <Paper sx={{ my: 2, py: 1.2, px: 2 }}>
    <Typography variant="h6">Mobile</Typography>
    <Divider sx={{ mb: 2 }} />
    <ChangeApiUrlButton variant="contained" confirm />
  </Paper>
);
