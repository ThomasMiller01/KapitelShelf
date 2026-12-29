import { yupResolver } from "@hookform/resolvers/yup";
import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  Typography,
} from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import { AccessTokenScopeDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { AuthTextField } from "../../../auth/components/AuthTextField";
import { useCreateAccessToken } from "../../hooks/api/useAccessTokens";
import {
  ACCESS_TOKEN_SCOPES,
  CreateAccessTokenSchema,
} from "../../utils/AccessTokenUtils";
import { CopyableText } from "../CopyableText";
import { AccountDialog } from "./AccountDialog";

interface CreateAccessTokenDialogProps {
  serverUrl: string;
  onClose: () => void;
}

export const CreateAccessTokenDialog = ({
  serverUrl,
  onClose,
}: CreateAccessTokenDialogProps): ReactElement => {
  const { profile } = useUserProfile();
  const { control, handleSubmit } = useForm({
    resolver: yupResolver(CreateAccessTokenSchema),
    defaultValues: {
      name: "",
      scope: AccessTokenScopeDTO.NUMBER_0,
    },
  });
  const { mutate, data, isPending, error } = useCreateAccessToken();

  // only closes with the button, because the token cannot be shown again
  if (data?.token) {
    return (
      <Dialog open fullWidth maxWidth="xs">
        <DialogTitle>Access token created</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Alert severity="warning">
              Copy the token now. It is not shown again.
            </Alert>
            <CopyableText label="Access token" value={data.token} />
            <CopyableText label="Server address" value={serverUrl} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button variant="contained" onClick={onClose}>
            Done
          </Button>
        </DialogActions>
      </Dialog>
    );
  }

  return (
    <AccountDialog
      title="Create access token"
      confirmText="Create"
      isPending={isPending}
      error={error}
      onSubmit={handleSubmit((values) => 
        mutate({ ...values, userId: profile?.id })
      )}
      onClose={onClose}
    >
      <Typography variant="body2" color="text.secondary">
        The assistant uses the library, shelves, ratings and notes of your
        current profile <b>{profile?.username}</b>.
      </Typography>
      <AuthTextField
        name="name"
        control={control}
        label="Name"
        autoComplete="off"
        autoFocus
        helperText="For example the assistant that uses it"
      />
      <AuthTextField
        name="scope"
        control={control}
        label="Access"
        select
        helperText="Assistants cannot change anything yet, so both options currently do the same"
      >
        {ACCESS_TOKEN_SCOPES.map(({ value, label }) => (
          <MenuItem key={value} value={value}>
            {label}
          </MenuItem>
        ))}
      </AuthTextField>
    </AccountDialog>
  );
};
