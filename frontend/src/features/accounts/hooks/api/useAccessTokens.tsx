import {
  type UseMutationResult,
  useMutation,
  type UseQueryResult,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";

import type {
  AccessTokenDTO,
  CreateAccessTokenDTO,
  CreatedAccessTokenDTO,
} from "../../../../lib/api/KapitelShelf.Api/api";
import { useApi } from "../../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";

const ACCESS_TOKENS_KEY = ["access-tokens"];

/**
 * List the access tokens of the current profile.
 */
export const useAccessTokensList = (): UseQueryResult<AccessTokenDTO[]> => {
  const { clients } = useApi();
  const { profile } = useUserProfile();

  return useQuery({
    queryKey: [...ACCESS_TOKENS_KEY, profile?.id],
    queryFn: async () => {
      const { data } = await clients.accessTokens.accessTokensGet(profile?.id);
      return data;
    },
    enabled: !!profile?.id,
    refetchOnMount: "always",
  });
};

/**
 * Create an access token. The dialog shows the token and the errors itself.
 */
export const useCreateAccessToken = (): UseMutationResult<
  CreatedAccessTokenDTO,
  Error,
  CreateAccessTokenDTO
> => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (values) => {
      const { data } = await clients.accessTokens.accessTokensPost(values);
      return data;
    },
    // do not keep the token after the dialog is closed
    gcTime: 0,
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ACCESS_TOKENS_KEY }),
  });
};

export const useRevokeAccessToken = (): UseMutationResult<
  void,
  Error,
  string
> => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (id) => {
      await clients.accessTokens.accessTokensAccessTokenIdDelete(id);
    },
    meta: {
      notify: {
        enabled: true,
        operation: "Revoking access token",
        showError: true,
        showSuccess: true,
      },
    },
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: ACCESS_TOKENS_KEY }),
  });
};
