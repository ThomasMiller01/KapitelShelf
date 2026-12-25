import { yupResolver } from "@hookform/resolvers/yup";
import { Typography } from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { AuthTextField } from "../../../auth/components/AuthTextField";
import { MIN_PASSWORD_LENGTH } from "../../../auth/utils/AuthSchema";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { ChangePasswordSchema } from "../../utils/AccountSchema";
import { AccountDialog } from "./AccountDialog";

interface ChangePasswordDialogProps {
  onClose: () => void;
}

export const ChangePasswordDialog = ({
  onClose,
}: ChangePasswordDialogProps): ReactElement => {
  const { clients } = useApi();
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(ChangePasswordSchema),
    defaultValues: {
      currentPassword: "",
      newPassword: "",
      confirmPassword: "",
    },
  });
  const { mutate, isPending, error } = useAccountMutation(
    "Changing password",
    (values: { currentPassword: string; newPassword: string }) =>
      clients.auth.authPasswordPut(values),
    onClose
  );

  return (
    <AccountDialog
      title="Change password"
      confirmText="Change password"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit(({ currentPassword, newPassword }) =>
        mutate({ currentPassword, newPassword })
      )}
      onClose={onClose}
    >
      <Typography variant="body2" color="text.secondary">
        You stay logged in here, but are logged out on all other devices.
      </Typography>
      <AuthTextField
        name="currentPassword"
        control={control}
        label="Current password"
        type="password"
        autoComplete="current-password"
        autoFocus
      />
      <AuthTextField
        name="newPassword"
        control={control}
        label="New password"
        type="password"
        autoComplete="new-password"
        helperText={`At least ${MIN_PASSWORD_LENGTH} characters`}
      />
      <AuthTextField
        name="confirmPassword"
        control={control}
        label="Repeat new password"
        type="password"
        autoComplete="new-password"
      />
    </AccountDialog>
  );
};
