import { useMutation } from "@tanstack/react-query";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { IsMobileApp } from "../../../../shared/utils/MobileUtils";

export const useOneDriveStartOAuthFlow = () => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  const redirectUrl = IsMobileApp()
    ? "kapitelshelf://auth/callback"
    : window.location.href;

  return useMutation({
    mutationFn: async () => {
      const { data } = await clients.onedrive.cloudstorageOnedriveOauthGet(
        redirectUrl,
        profile?.id,
      );
      window.location.href = data;
    },
  });
};
