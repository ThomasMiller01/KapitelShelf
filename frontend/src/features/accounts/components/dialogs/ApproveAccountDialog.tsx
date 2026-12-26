import { yupResolver } from "@hookform/resolvers/yup";
import { Typography } from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { ApproveAccountSchema } from "../../utils/AccountSchema";
import { RoleSelect } from "../RoleSelect";
import { AccountDialog } from "./AccountDialog";

interface ApproveAccountDialogProps {
  account: AccountDTO;
  onClose: () => void;
}

export const ApproveAccountDialog = ({
  account,
  onClose,
}: ApproveAccountDialogProps): ReactElement => {
  const { clients } = useApi();
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(ApproveAccountSchema),
    defaultValues: { role: "User" },
  });
  const { mutate, isPending, error } = useAccountMutation(
    "Approving account",
    (values: { role: string }) =>
      clients.accounts.accountsAccountIdRolePut(account.id ?? "", values),
    onClose
  );

  return (
    <AccountDialog
      title={`Approve ${account.username}`}
      confirmText="Approve"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit((values) => mutate(values))}
      onClose={onClose}
    >
      <Typography variant="body2" color="text.secondary">
        The user can log in after you approve the account.
      </Typography>
      <RoleSelect name="role" control={control} />
    </AccountDialog>
  );
};
