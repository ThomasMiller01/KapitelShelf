import { yupResolver } from "@hookform/resolvers/yup";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import { useApi } from "../../../../shared/contexts/ApiProvider";
import { AuthTextField } from "../../../auth/components/AuthTextField";
import { MIN_PASSWORD_LENGTH } from "../../../auth/utils/AuthSchema";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { CreateAccountSchema } from "../../utils/AccountSchema";
import { RoleSelect } from "../RoleSelect";
import { AccountDialog } from "./AccountDialog";

interface CreateAccountDialogProps {
  onClose: () => void;
}

export const CreateAccountDialog = ({
  onClose,
}: CreateAccountDialogProps): ReactElement => {
  const { clients } = useApi();
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(CreateAccountSchema),
    defaultValues: { username: "", password: "", role: "User" },
  });
  const { mutate, isPending, error } = useAccountMutation(
    "Creating account",
    (values: { username: string; password: string; role: string }) =>
      clients.accounts.accountsPost(values),
    onClose
  );

  return (
    <AccountDialog
      title="Create account"
      confirmText="Create"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit((values) => mutate(values))}
      onClose={onClose}
    >
      <AuthTextField
        name="username"
        control={control}
        label="Username"
        autoComplete="off"
        autoFocus
      />
      <AuthTextField
        name="password"
        control={control}
        label="Password"
        type="password"
        autoComplete="new-password"
        helperText={`At least ${MIN_PASSWORD_LENGTH} characters`}
      />
      <RoleSelect name="role" control={control} />
    </AccountDialog>
  );
};
