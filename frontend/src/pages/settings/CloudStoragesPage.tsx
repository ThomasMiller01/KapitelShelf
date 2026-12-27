import { Box, Stack, Typography } from "@mui/material";
import { type ReactElement } from "react";

import { OneDriveSettings } from "../../features/cloudstorage";

export const CloudStoragesPage = (): ReactElement => (
  <Box padding="20px">
    <Typography variant="h5">Cloud Storages</Typography>
    <Typography color="text.secondary" mb={4}>
      Connect your cloud providers to import books from them.
    </Typography>
    {/* one section per provider */}
    <Stack spacing={5}>
      <OneDriveSettings />
    </Stack>
  </Box>
);
