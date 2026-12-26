import { Box, Chip, Tooltip } from "@mui/material";
import type { ReactElement } from "react";

import type { AccountDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { AccountStatus } from "../utils/AccountUtils";

interface AccountStatusLabelProps {
  account: AccountDTO;
  dotOnly?: boolean;
}

export const AccountStatusLabel = ({
  account,
  dotOnly = false,
}: AccountStatusLabelProps): ReactElement => {
  const { label, color } = AccountStatus(account);

  if (!dotOnly) {
    return <Chip size="small" variant="outlined" label={label} color={color} />;
  }

  return (
    <Tooltip title={label} enterTouchDelay={0}>
      <Box
        role="img"
        aria-label={label}
        sx={{
          width: 10,
          height: 10,
          flexShrink: 0,
          borderRadius: "50%",
          bgcolor: `${color}.main`,
        }}
      />
    </Tooltip>
  );
};
