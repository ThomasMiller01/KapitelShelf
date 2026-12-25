import { Typography } from "@mui/material";
import type { ReactElement } from "react";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { AccountDialog } from "./AccountDialog";

interface DeleteAccountDialogProps {
  account: AccountDTO;
  onClose: () => void;
}

export const DeleteAccountDialog = ({
  account,
  onClose,
}: DeleteAccountDialogProps): ReactElement => {
  const { clients } = useApi();
  const { mutate, isPending, error } = useAccountMutation<void>(
    "Deleting account",
    () => clients.accounts.accountsAccountIdDelete(account.id ?? ""),
    onClose
  );

  return (
    <AccountDialog
      title={`Delete ${account.username}`}
      confirmText="Delete"
      confirmColor="error"
      isPending={isPending}
      error={error}
      onSubmit={(event) => {
        event.preventDefault();
        mutate();
      }}
      onClose={onClose}
    >
      <Typography>
        The user is logged out and the account is deleted. This cannot be
        undone. Books and user profiles are kept.
      </Typography>
      {account.provider && (
        <Typography>
          Logging in with {account.provider} again creates a new account that
          waits for approval. Disable the account to block the user instead.
        </Typography>
      )}
    </AccountDialog>
  );
};
