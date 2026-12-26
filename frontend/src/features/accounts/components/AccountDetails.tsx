import LockResetIcon from "@mui/icons-material/LockReset";
import {
  Box,
  Button,
  Container,
  Divider,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, type ReactNode, useState } from "react";

import { useAuth } from "../../../shared/hooks/useAuth";
import { LogoutButton } from "../../auth";
import { AccountRole } from "../utils/AccountUtils";
import { ChangePasswordDialog } from "./dialogs/ChangePasswordDialog";
import { RoleLabel } from "./RoleLabel";

interface AccountRowProps {
  label: string;
  children: ReactNode;
}

const AccountRow = ({ label, children }: AccountRowProps): ReactElement => (
  <Stack
    direction="row"
    spacing={2}
    alignItems="center"
    justifyContent="space-between"
    sx={{ px: 2, py: 1.5 }}
  >
    <Typography variant="body2" color="text.secondary">
      {label}
    </Typography>
    <Typography
      variant="body2"
      component="div"
      sx={{ minWidth: 0, overflowWrap: "anywhere" }}
    >
      {children}
    </Typography>
  </Stack>
);

export const AccountDetails = (): ReactElement | null => {
  const { account } = useAuth();
  const [passwordOpen, setPasswordOpen] = useState(false);

  if (!account) {
    return null;
  }

  return (
    <Container maxWidth="sm">
      <Paper variant="outlined">
        <Box sx={{ px: 2, py: 1.5 }}>
          <Typography variant="h6">Account</Typography>
          <Typography variant="body2" color="text.secondary">
            The account stays the same when you switch profiles.
          </Typography>
        </Box>
        <Divider />
        <Stack divider={<Divider />}>
          <AccountRow label="Username">{account.username}</AccountRow>
          <AccountRow label="Role">
            <RoleLabel {...AccountRole(account)} />
          </AccountRow>
          <AccountRow label="Provider">
            {account.provider ?? "KapitelShelf"}
          </AccountRow>
        </Stack>
        <Divider />
        <Stack
          direction="row"
          justifyContent="end"
          flexWrap="wrap"
          gap={1}
          sx={{ px: 2, py: 1.5 }}
        >
          {/* external accounts have no password in KapitelShelf */}
          {!account.provider && (
            <Button
              variant="outlined"
              startIcon={<LockResetIcon />}
              onClick={() => setPasswordOpen(true)}
              size="small"
            >
              Change password
            </Button>
          )}
          <LogoutButton size="small" color="error" variant="contained" />
        </Stack>
      </Paper>
      {passwordOpen && (
        <ChangePasswordDialog onClose={() => setPasswordOpen(false)} />
      )}
    </Container>
  );
};
