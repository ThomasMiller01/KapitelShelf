import { yupResolver } from "@hookform/resolvers/yup";
import { Alert, Button, Divider, Link, Stack } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type ReactElement, useEffect } from "react";
import { useForm, useWatch } from "react-hook-form";

import { useApi } from "../../../shared/contexts/ApiProvider";
import { useAuth } from "../../../shared/hooks/useAuth";
import { SETUP_REQUIRED_KEY } from "../hooks/useSetupRequired";
import { AuthErrorMessage } from "../utils/AuthErrorUtils";
import {
  IsSetupCodeValid,
  MIN_PASSWORD_LENGTH,
  type SetupFormValues,
  SetupSchema,
} from "../utils/AuthSchema";
import { AuthTextField } from "./AuthTextField";

export const SetupForm = (): ReactElement => {
  const { clients } = useApi();
  const { login } = useAuth();
  const queryClient = useQueryClient();

  const {
    mutate: submitSetup,
    isPending,
    error,
  } = useMutation({
    mutationFn: async ({ code, username, password }: SetupFormValues) => {
      await clients.setup.setupPost({ code, username, password });

      // if this login fails, the setup page redirects to the login page
      await login(username, password).finally(() =>
        queryClient.setQueryData(SETUP_REQUIRED_KEY, false)
      );
    },
  });

  const {
    control,
    handleSubmit,
    trigger: triggerValidation,
    formState: { isValid, touchedFields },
  } = useForm({
    resolver: yupResolver(SetupSchema),
    // show errors before submitting, the button is disabled until all are fixed
    mode: "onTouched",
    defaultValues: {
      code: "",
      username: "",
      password: "",
      confirmPassword: "",
    },
  });

  // the account can only be created with a valid setup code
  const code = useWatch({ control, name: "code" });
  const isCodeValid = IsSetupCodeValid(code);

  // changing the password can also fix or break the repeated one
  const password = useWatch({ control, name: "password" });
  const isRepeatTouched = Boolean(touchedFields.confirmPassword);
  useEffect(() => {
    if (isRepeatTouched) {
      void triggerValidation("confirmPassword");
    }
  }, [password, isRepeatTouched, triggerValidation]);

  return (
    <form onSubmit={handleSubmit((values) => submitSetup(values))} noValidate>
      <Stack spacing={2}>
        {error && <Alert severity="error">{AuthErrorMessage(error)}</Alert>}
        <AuthTextField
          name="code"
          control={control}
          label="Setup code"
          type="password"
          autoComplete="off"
          helperText={
            <>
              A one-time code created during installation, only needed for this
              setup.{" "}
              <Link
                href="https://github.com/ThomasMiller01/KapitelShelf/blob/main/docs/quickstart.md#2-create-the-first-administrator-account"
                target="_blank"
                rel="noopener"
              >
                Where do I find it?
              </Link>
            </>
          }
          autoFocus
        />
        <Divider sx={{ borderStyle: "dashed" }} />
        <AuthTextField
          name="username"
          control={control}
          label="Username"
          autoComplete="username"
          disabled={!isCodeValid}
        />
        <Stack spacing={1}>
          <AuthTextField
            name="password"
            control={control}
            label="Password"
            type="password"
            autoComplete="new-password"
            disabled={!isCodeValid}
            helperText={`At least ${MIN_PASSWORD_LENGTH} characters`}
          />
          <AuthTextField
            name="confirmPassword"
            control={control}
            label="Repeat password"
            type="password"
            autoComplete="new-password"
            disabled={!isCodeValid}
          />
        </Stack>
        <Button
          type="submit"
          variant="contained"
          loading={isPending}
          disabled={!isValid || !isCodeValid}
        >
          Create administrator
        </Button>
      </Stack>
    </form>
  );
};
