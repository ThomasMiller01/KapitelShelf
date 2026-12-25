import { yupResolver } from "@hookform/resolvers/yup";
import { Typography } from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import type { AccountDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { AuthTextField } from "../../../auth/components/AuthTextField";
import { useAccountMutation } from "../../hooks/api/useAccountMutation";
import { EditAccountSchema } from "../../utils/AccountSchema";
import { RoleSelect } from "../RoleSelect";
import { AccountDialog } from "./AccountDialog";

interface EditAccountDialogProps {
  account: AccountDTO;
  isOwn: boolean;
  onClose: () => void;
}

export const EditAccountDialog = ({
  account,
  isOwn,
  onClose,
}: EditAccountDialogProps): ReactElement => {
  const { clients } = useApi();
  const currentRole = account.role ?? "";
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(EditAccountSchema),
    defaultValues: { username: account.username ?? "", role: currentRole },
  });
  const { mutate, isPending, error } = useAccountMutation(
    "Updating account",
    async ({ username, role }: { username: string; role: string }) => {
      const id = account.id ?? "";
      if (username !== account.username) {
        await clients.accounts.accountsAccountIdPut(id, { username });
      }
      if (role !== currentRole) {
        await clients.accounts.accountsAccountIdRolePut(id, {
          role: role || null,
        });
      }
    },
    onClose
  );

  return (
    <AccountDialog
      title={`Edit ${account.username}`}
      confirmText="Save"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit((values) => mutate(values))}
      onClose={onClose}
    >
      {/* the username of external accounts is managed by the provider */}
      {!account.provider && (
        <AuthTextField
          name="username"
          control={control}
          label="Username"
          autoComplete="off"
          autoFocus
        />
      )}
      <RoleSelect
        name="role"
        control={control}
        allowNoAccess
        disabled={isOwn}
        helperText={isOwn ? "You cannot change your own role" : undefined}
      />
      {!isOwn && (
        <Typography variant="body2" color="text.secondary">
          Changes log the user out.
        </Typography>
      )}
    </AccountDialog>
  );
};
