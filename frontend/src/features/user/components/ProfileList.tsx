import { Box, Stack } from "@mui/material";
import type { ReactElement } from "react";
import { useNavigate } from "react-router-dom";

import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { ChangeApiUrlButton } from "../../../shared/components/mobile/ChangeApiUrlButton";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { useUsersList } from "../hooks/api/useUsersList";
import { AddProfileCard, UserProfileCard } from "./UserProfileCard";

export const ProfileList = (): ReactElement => {
  const { setProfile } = useUserProfile();
  const navigate = useNavigate();

  const { data: userProfiles, isLoading, isError, refetch } = useUsersList();

  if (isLoading) {
    return (
      <Box padding="20px">
        <LoadingCard
          useImage
          delayed
          itemName="User Profiles"
          showRandomFacts
        />
      </Box>
    );
  }

  if (isError || userProfiles === undefined || userProfiles === null) {
    return (
      <Box padding="20px">
        <RequestErrorCard itemName="User Profiles" useImage onRetry={refetch}>
          <ChangeApiUrlButton />
        </RequestErrorCard>
      </Box>
    );
  }

  return (
    <Stack
      direction="row"
      flexWrap="wrap"
      justifyContent="center"
      gap={{ xs: 2.5, sm: 4 }}
      maxWidth="lg"
    >
      {userProfiles.map((userProfile) => (
        <UserProfileCard
          key={userProfile.id}
          userProfile={userProfile}
          onClick={setProfile}
        />
      ))}
      <AddProfileCard onClick={() => navigate("/create-user-profile")} />
    </Stack>
  );
};
