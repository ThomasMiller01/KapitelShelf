import { Box } from "@mui/material";
import type { ReactElement } from "react";

import type { CloudTypeDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { CloudTypeToColor } from "../utils/CloudStorageUtils";
import { CloudStorageIcon } from "./CloudStorageIcon";

interface CloudProviderBadgeProps {
  type: CloudTypeDTO | undefined;
  size?: number;
}

/**
 * The provider icon on the color of the provider.
 */
export const CloudProviderBadge = ({
  type,
  size = 44,
}: CloudProviderBadgeProps): ReactElement => (
  <Box
    sx={{
      display: "flex",
      alignItems: "center",
      justifyContent: "center",
      flexShrink: 0,
      width: size,
      height: size,
      borderRadius: `${size / 4}px`,
      bgcolor: CloudTypeToColor(type),
      color: "common.white",
    }}
  >
    <CloudStorageIcon type={type} sx={{ fontSize: size * 0.6 }} />
  </Box>
);
