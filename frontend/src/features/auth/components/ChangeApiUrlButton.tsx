import EditSquareIcon from "@mui/icons-material/EditSquare";
import { Button } from "@mui/material";
import type { ReactElement } from "react";

import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import {
  ChangeMobileApiBaseUrl,
  IsMobileApp,
} from "../../../shared/utils/MobileUtils";

/**
 * Lets the mobile app use a different backend while logged out.
 */
export const ChangeApiUrlButton = (): ReactElement | null => {
  const { clearProfile } = useUserProfile();

  if (!IsMobileApp()) {
    return null;
  }

  return (
    <Button
      size="small"
      variant="outlined"
      startIcon={<EditSquareIcon />}
      onClick={() => {
        clearProfile();
        void ChangeMobileApiBaseUrl();
      }}
      sx={{
        width: "fit-content",
        margin: "0 auto !important",
        marginTop: "30px !important",
      }}
    >
      Change API URL
    </Button>
  );
};
