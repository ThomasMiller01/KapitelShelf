import { useQuery, useQueryClient } from "@tanstack/react-query";
import axios, { isAxiosError } from "axios";
import {
  createContext,
  type ReactElement,
  type ReactNode,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from "react";

import type { AccountDTO } from "../../lib/api/KapitelShelf.Api/api";
import { IsMobileApiBaseUrlConfigured, IsMobileApp } from "../utils/MobileUtils";
import { MINUTE_MS } from "../utils/TimeUtils";
import { useApi } from "./ApiProvider";

export const ACCOUNT_KEY = ["auth-account"];
const ADMIN_ROLE = "Admin";

export interface AuthContextProps {
  account: AccountDTO | null;
  isAuthenticated: boolean;
  isAdmin: boolean;
  isLoading: boolean;
  isError: boolean;
  sessionExpired: boolean;
  retry: () => void;
  login: (username: string, password: string) => Promise<void>;
  // completes an external login that the mobile app started in the browser
  completeAppLogin: (code: string, verifier: string) => Promise<void>;
  // returns the url to also log out of an external provider
  logout: () => Promise<string | null>;
}

export const AuthContext = createContext<AuthContextProps | undefined>(
  undefined
);

export const AuthProvider = ({
  children,
}: {
  children: ReactNode;
}): ReactElement => {
  const { clients } = useApi();
  const queryClient = useQueryClient();
  const [sessionExpired, setSessionExpired] = useState(false);

  // the mobile app has to know the backend first
  const isApiConfigured = !IsMobileApp() || IsMobileApiBaseUrlConfigured();

  const loadAccount = useCallback(async (): Promise<AccountDTO | null> => {
    try {
      const { data } = await clients.auth.authMeGet();
      return data;
    } catch (error) {
      if (isAxiosError(error) && error.response?.status === 401) {
        return null;
      }
      throw error;
    }
  }, [clients.auth]);

  const { data, isPending, isError, refetch } = useQuery({
    queryKey: ACCOUNT_KEY,
    queryFn: loadAccount,
    enabled: isApiConfigured,
    // notice an expired session or a changed role while the page is open
    refetchInterval: 5 * MINUTE_MS,
  });
  const account = data ?? null;

  // any request can be the first one to notice that the session has expired
  useEffect(() => {
    const interceptor = axios.interceptors.response.use(
      undefined,
      (error: unknown) => {
        if (
          isAxiosError(error) &&
          error.response?.status === 401 &&
          queryClient.getQueryData(ACCOUNT_KEY)
        ) {
          setSessionExpired(true);
          queryClient.setQueryData(ACCOUNT_KEY, null);
        }
        return Promise.reject(error);
      }
    );
    return (): void => axios.interceptors.response.eject(interceptor);
  }, [queryClient]);

  const startSession = useCallback(
    async (request: Promise<unknown>): Promise<void> => {
      await request;

      // an older response must not overwrite the new account
      await queryClient.cancelQueries({ queryKey: ACCOUNT_KEY });
      const newAccount = await loadAccount();
      if (newAccount === null) {
        throw new Error(
          "Your browser did not keep the login. Please check that cookies are allowed."
        );
      }

      setSessionExpired(false);
      queryClient.setQueryData(ACCOUNT_KEY, newAccount);
    },
    [loadAccount, queryClient]
  );

  const login = useCallback(
    (username: string, password: string): Promise<void> =>
      startSession(clients.auth.authLoginPost({ username, password })),
    [clients.auth, startSession]
  );

  const completeAppLogin = useCallback(
    (code: string, verifier: string): Promise<void> =>
      startSession(clients.auth.authAppLoginPost({ code, verifier })),
    [clients.auth, startSession]
  );

  const logout = useCallback(async (): Promise<string | null> => {
    const { data: result } = await clients.auth.authLogoutPost();

    await queryClient.cancelQueries({ queryKey: ACCOUNT_KEY });
    setSessionExpired(false);
    queryClient.setQueryData(ACCOUNT_KEY, null);

    // do not show data of this account to the next one
    queryClient.removeQueries({
      predicate: (query) => query.queryKey[0] !== ACCOUNT_KEY[0],
    });

    return result.redirectUrl ?? null;
  }, [clients.auth, queryClient]);

  const value = useMemo<AuthContextProps>(
    () => ({
      account,
      isAuthenticated: account !== null,
      isAdmin: account?.role === ADMIN_ROLE,
      isLoading: isPending,
      isError: isError && data === undefined,
      sessionExpired,
      retry: () => void refetch(),
      login,
      completeAppLogin,
      logout,
    }),
    [
      account,
      completeAppLogin,
      data,
      isError,
      isPending,
      login,
      logout,
      refetch,
      sessionExpired,
    ]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};
