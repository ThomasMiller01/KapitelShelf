import { type UseMutationResult, useMutation } from "@tanstack/react-query";

import { useAuth } from "../../../shared/hooks/useAuth";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { OpenExternalPage } from "../../../shared/utils/MobileUtils";

export const useLogout = (): UseMutationResult<void, Error, void> => {
  const { logout } = useAuth();
  const { clearProfile } = useUserProfile();

  return useMutation({
    mutationFn: async () => {
      const providerLogoutUrl = await logout();
      clearProfile();

      // the provider returns to the login page afterwards
      if (providerLogoutUrl) {
        await OpenExternalPage(providerLogoutUrl);
      }
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Logging out",
      },
    },
  });
};
