import EditSquareIcon from "@mui/icons-material/EditSquare";
import { Button, type ButtonProps } from "@mui/material";
import { type ReactElement, useState } from "react";

import { useUserProfile } from "../../hooks/useUserProfile";
import { ChangeMobileApiBaseUrl, IsMobileApp } from "../../utils/MobileUtils";
import ConfirmDialog from "../base/feedback/ConfirmDialog";

interface ChangeApiUrlButtonProps
  extends Pick<ButtonProps, "size" | "sx" | "variant"> {
  confirm?: boolean;
}

/**
 * Lets the mobile app use a different backend, hidden on the web.
 */
export const ChangeApiUrlButton = ({
  confirm = false,
  variant = "outlined",
  ...props
}: ChangeApiUrlButtonProps): ReactElement | null => {
  const { clearProfile } = useUserProfile();
  const [confirmOpen, setConfirmOpen] = useState(false);

  if (!IsMobileApp()) {
    return null;
  }

  const changeUrl = (): void => {
    setConfirmOpen(false);
    clearProfile();
    void ChangeMobileApiBaseUrl();
  };

  return (
    <>
      <Button
        {...props}
        variant={variant}
        size="small"
        startIcon={<EditSquareIcon />}
        onClick={confirm ? (): void => setConfirmOpen(true) : changeUrl}
      >
        Change API URL
      </Button>
      {confirm && (
        <ConfirmDialog
          open={confirmOpen}
          onCancel={() => setConfirmOpen(false)}
          onConfirm={changeUrl}
          title="Confirm to change the API URL"
          description="Are you sure you want to change the API URL? This will log you out of the app."
          confirmText="Change URL"
        />
      )}
    </>
  );
};
