import type { ReactElement } from "react";
import { Navigate, useLocation } from "react-router-dom";

import { AuthCard, LoginForm, useSetupRequired } from "../../features/auth";
import { useAuth } from "../../shared/hooks/useAuth";

export const LoginPage = (): ReactElement => {
  const { isAuthenticated } = useAuth();
  const { data: setupRequired } = useSetupRequired();
  const location = useLocation();

  if (isAuthenticated) {
    // return to the page that required the login
    return <Navigate to={location.state?.from ?? "/"} replace />;
  }

  if (setupRequired) {
    return <Navigate to="/setup" replace />;
  }

  return (
    <AuthCard title="Welcome back">
      <LoginForm />
    </AuthCard>
  );
};
