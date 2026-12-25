import { type UseMutationResult, useMutation } from "@tanstack/react-query";

import { useAuth } from "../../../shared/hooks/useAuth";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";

export const useLogout = (): UseMutationResult<void, Error, void> => {
  const { logout } = useAuth();
  const { clearProfile } = useUserProfile();

  return useMutation({
    mutationFn: async () => {
      const providerLogoutUrl = await logout();
      clearProfile();

      // the provider returns to the login page afterwards
      if (providerLogoutUrl) {
        window.location.assign(providerLogoutUrl);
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
