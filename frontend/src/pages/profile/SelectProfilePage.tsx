import LogoutIcon from "@mui/icons-material/Logout";
import { Box, Button } from "@mui/material";
import type { ReactElement } from "react";

import { useLogout } from "../../features/auth";
import { ProfileList } from "../../features/user";
import FancyText from "../../shared/components/FancyText";
import { useAuth } from "../../shared/hooks/useAuth";

export const SelectProfilePage = (): ReactElement => {
  const { account } = useAuth();
  const { mutate: logout, isPending } = useLogout();

  return (
    <Box
      minHeight="90vh"
      display="flex"
      padding="20px"
      flexDirection="column"
      alignItems="center"
      justifyContent="center"
      bgcolor="background.default"
    >
      <FancyText variant="h4" sx={{ mb: 6 }}>
        Who's reading?
      </FancyText>
      <ProfileList />
      {account && (
        <Button
          startIcon={<LogoutIcon />}
          onClick={() => logout()}
          loading={isPending}
          loadingPosition="start"
          sx={{ mt: 6 }}
        >
          Log out ({account.username})
        </Button>
      )}
    </Box>
  );
};
