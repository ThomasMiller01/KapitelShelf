import { Box, Typography } from "@mui/material";
import type { ReactElement } from "react";

import { ManageAccountsList } from "../../features/accounts";

export const AccountsPage = (): ReactElement => (
  <Box padding="20px">
    <Typography variant="h5" gutterBottom>
      Accounts
    </Typography>
    <ManageAccountsList />
  </Box>
);
