import { yupResolver } from "@hookform/resolvers/yup";
import { Alert, Button, Divider, Stack } from "@mui/material";
import { useMutation } from "@tanstack/react-query";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";
import { useSearchParams } from "react-router-dom";

import { useApi } from "../../../shared/contexts/ApiProvider";
import { useAuth } from "../../../shared/hooks/useAuth";
import { IsMobileApp } from "../../../shared/utils/MobileUtils";
import { useLoginProviders } from "../hooks/useLoginProviders";
import { StartAppLogin } from "../utils/AppLoginUtils";
import { AuthErrorMessage, ExternalLoginError } from "../utils/AuthErrorUtils";
import { type LoginFormValues, LoginSchema } from "../utils/AuthSchema";
import { AuthTextField } from "./AuthTextField";

export const LoginForm = (): ReactElement => {
  const { basePath } = useApi();
  const { login, sessionExpired } = useAuth();
  const { data: providers } = useLoginProviders();

  // the api returns here with an error code when an external login fails
  const [searchParams] = useSearchParams();
  const externalError = ExternalLoginError(searchParams.get("error"));

  const {
    mutate: submitLogin,
    isPending,
    error,
  } = useMutation({
    mutationFn: ({ username, password }: LoginFormValues) =>
      login(username, password),
  });

  const { control, handleSubmit } = useForm({
    resolver: yupResolver(LoginSchema),
    defaultValues: { username: "", password: "" },
  });

  return (
    <form onSubmit={handleSubmit((values) => submitLogin(values))} noValidate>
      <Stack spacing={2}>
        {externalError && !error && (
          <Alert severity={externalError.severity}>
            {externalError.message}
          </Alert>
        )}
        {sessionExpired && !externalError && !error && (
          <Alert severity="info">
            Your session has expired. Please log in again.
          </Alert>
        )}
        {error && <Alert severity="error">{AuthErrorMessage(error)}</Alert>}
        <AuthTextField
          name="username"
          control={control}
          label="Username"
          autoComplete="username"
          autoFocus
        />
        <AuthTextField
          name="password"
          control={control}
          label="Password"
          type="password"
          autoComplete="current-password"
        />
        <Button type="submit" variant="contained" loading={isPending}>
          Log in
        </Button>
        {(providers?.length ?? 0) > 0 && <Divider>or</Divider>}
        {providers?.map((provider) => {
          const loginUrl = `${basePath}/auth/providers/${provider.name}/login`;
          return (
            <Button
              key={provider.name}
              variant="outlined"
              {...(IsMobileApp()
                ? { onClick: () => void StartAppLogin(loginUrl) }
                : { href: loginUrl })}
            >
              Log in with {provider.displayName}
            </Button>
          );
        })}
      </Stack>
    </form>
  );
};
