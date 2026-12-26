import { Box } from "@mui/material";
import type { ReactElement } from "react";

import { LogoutButton } from "../../features/auth";
import { ProfileList } from "../../features/user";
import FancyText from "../../shared/components/FancyText";
import { useAuth } from "../../shared/hooks/useAuth";

export const SelectProfilePage = (): ReactElement => {
  const { account } = useAuth();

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
        <LogoutButton sx={{ mt: 6, textTransform: "none" }}>
          Log out ({account.username})
        </LogoutButton>
      )}
    </Box>
  );
};
