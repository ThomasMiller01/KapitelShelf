import LogoutIcon from "@mui/icons-material/Logout";
import { Button, Container, Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";

import { Property } from "../../../shared/components/base/Property";
import { useAuth } from "../../../shared/hooks/useAuth";
import { useLogout } from "../hooks/useLogout";

export const AccountDetails = (): ReactElement | null => {
  const { account, isAdmin } = useAuth();
  const { mutate: logout, isPending } = useLogout();

  // there is no account in the mobile app
  if (!account) {
    return null;
  }

  return (
    <Container maxWidth="sm">
      <Typography variant="h6">Account</Typography>
      <Typography variant="body2" color="text.secondary" gutterBottom>
        The account stays the same when you switch profiles.
      </Typography>
      <Stack
        direction={{ xs: "column", sm: "row" }}
        spacing={{ xs: 2, sm: 4 }}
        my={2}
      >
        <Property label="Username">{account.username}</Property>
        <Property label="Role">{isAdmin ? "Administrator" : "User"}</Property>
        <Property label="Provider">
          {account.provider ?? "KapitelShelf"}
        </Property>
      </Stack>
      <Button
        variant="outlined"
        startIcon={<LogoutIcon />}
        onClick={() => logout()}
        loading={isPending}
        loadingPosition="start"
        size="small"
      >
        Log out
      </Button>
    </Container>
  );
};
