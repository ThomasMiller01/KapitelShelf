import { Typography } from "@mui/material";
import type { ReactElement } from "react";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { AccountDialog } from "./AccountDialog";

interface DisableAccountDialogProps {
  account: AccountDTO;
  onClose: () => void;
}

export const DisableAccountDialog = ({
  account,
  onClose,
}: DisableAccountDialogProps): ReactElement => {
  const { clients } = useApi();
  const disabled = !account.isDisabled;
  const { mutate, isPending, error } = useAccountMutation<void>(
    disabled ? "Disabling account" : "Enabling account",
    () =>
      clients.accounts.accountsAccountIdDisabledPut(account.id ?? "", {
        disabled,
      }),
    onClose
  );

  return (
    <AccountDialog
      title={`${disabled ? "Disable" : "Enable"} ${account.username}`}
      confirmText={disabled ? "Disable" : "Enable"}
      confirmColor={disabled ? "warning" : "primary"}
      isPending={isPending}
      error={error}
      onSubmit={(event) => {
        event.preventDefault();
        mutate();
      }}
      onClose={onClose}
    >
      <Typography>
        {disabled
          ? "The user is logged out and cannot log in until you enable the account again."
          : "The user can log in again."}
      </Typography>
    </AccountDialog>
  );
};
