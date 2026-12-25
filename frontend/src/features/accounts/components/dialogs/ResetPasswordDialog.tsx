import { yupResolver } from "@hookform/resolvers/yup";
import { Typography } from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { AuthTextField } from "../../../auth/components/AuthTextField";
import { MIN_PASSWORD_LENGTH } from "../../../auth/utils/AuthSchema";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { ResetPasswordSchema } from "../../utils/AccountSchema";
import { AccountDialog } from "./AccountDialog";

interface ResetPasswordDialogProps {
  account: AccountDTO;
  onClose: () => void;
}

export const ResetPasswordDialog = ({
  account,
  onClose,
}: ResetPasswordDialogProps): ReactElement => {
  const { clients } = useApi();
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(ResetPasswordSchema),
    defaultValues: { newPassword: "" },
  });
  const { mutate, isPending, error } = useAccountMutation(
    "Resetting password",
    (values: { newPassword: string }) =>
      clients.accounts.accountsAccountIdPasswordPut(account.id ?? "", values),
    onClose
  );

  return (
    <AccountDialog
      title={`Reset password of ${account.username}`}
      confirmText="Reset password"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit((values) => mutate(values))}
      onClose={onClose}
    >
      <Typography variant="body2" color="text.secondary">
        This logs the user out. Tell them the new password, they can change it
        in their profile.
      </Typography>
      <AuthTextField
        name="newPassword"
        control={control}
        label="New password"
        type="password"
        autoComplete="new-password"
        helperText={`At least ${MIN_PASSWORD_LENGTH} characters`}
        autoFocus
      />
    </AccountDialog>
  );
};
