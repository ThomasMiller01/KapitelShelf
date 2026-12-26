import { Container, Typography } from "@mui/material";
import type { ReactElement } from "react";

import { ProfileImageTypeDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { GetUserColor } from "../utils/UserProfileUtils";
import { ProfileCard } from "./ProfileCard";

export const ProfileDetails = (): ReactElement => {
  const { profile } = useUserProfile();

  const image = profile?.image ?? ProfileImageTypeDTO.NUMBER_0;
  const color = profile?.color || GetUserColor(profile?.username);

  return (
    <Container maxWidth="sm">
      <ProfileCard image={image} color={color}>
        <Typography variant="h5" sx={{ overflowWrap: "anywhere" }}>
          {profile?.username}
        </Typography>
      </ProfileCard>
    </Container>
  );
};
