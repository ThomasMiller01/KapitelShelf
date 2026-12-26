import { Typography } from "@mui/material";
import type { ReactElement } from "react";
import { Navigate } from "react-router-dom";

import { AuthCard, SetupForm, useSetupRequired } from "../../features/auth";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";
import { useAuth } from "../../shared/hooks/useAuth";

export const SetupPage = (): ReactElement => {
  const { isAuthenticated } = useAuth();
  const { data: setupRequired, isPending, refetch } = useSetupRequired();

  if (isAuthenticated) {
    return <Navigate to="/" replace />;
  }

  if (isPending) {
    return <LoadingCard useImage delayed itemName="Setup" />;
  }

  if (setupRequired === undefined) {
    return <RequestErrorCard useImage itemName="Setup" onRetry={refetch} />;
  }

  if (!setupRequired) {
    return <Navigate to="/login" replace />;
  }

  return (
    <AuthCard title="Welcome!">
      <Typography variant="body2" color="text.secondary">
        Create the administrator account to get started.
      </Typography>
      <SetupForm />
    </AuthCard>
  );
};
