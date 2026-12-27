import { alpha, Box, Stack, Typography } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import {
  CloudTypeToColor,
  CloudTypeToString,
} from "../utils/CloudStorageUtils";
import { CloudProviderBadge } from "./CloudProviderBadge";

interface CloudStorageHeaderProps {
  cloudstorage: CloudStorageDTO;
  // shown next to the owner
  children?: ReactNode;
}

/**
 * The provider and owner of a storage, tinted in the color of the provider.
 */
export const CloudStorageHeader = ({
  cloudstorage,
  children,
}: CloudStorageHeaderProps): ReactElement => (
  <Stack
    direction="row"
    flexWrap="wrap"
    alignItems="center"
    gap={2}
    sx={{ p: 2, bgcolor: alpha(CloudTypeToColor(cloudstorage.type), 0.12) }}
  >
    <CloudProviderBadge type={cloudstorage.type} size={64} />
    <Box sx={{ flex: "1 1 0", minWidth: 0 }}>
      <Typography variant="body2" color="text.secondary">
        {CloudTypeToString(cloudstorage.type)}
      </Typography>
      <Typography
        variant="h6"
        lineHeight={1.3}
        noWrap
        title={cloudstorage.cloudOwnerName ?? ""}
      >
        {cloudstorage.cloudOwnerName}
      </Typography>
      <Typography
        variant="body2"
        color="text.secondary"
        noWrap
        title={cloudstorage.cloudOwnerEmail ?? ""}
      >
        {cloudstorage.cloudOwnerEmail}
      </Typography>
    </Box>
    {children}
  </Stack>
);
