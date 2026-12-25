import { Stack } from "@mui/material";
import type { ReactElement } from "react";
import { Navigate, useLocation } from "react-router-dom";

import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useAuth } from "../../../shared/hooks/useAuth";
import { ChangeApiUrlButton } from "./ChangeApiUrlButton";

interface RequireAuthProps {
  children: ReactElement;
}

export const RequireAuth = ({ children }: RequireAuthProps): ReactElement => {
  const { isAuthenticated, isLoading, isError, retry } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Account" />;
  }

  if (isError) {
    return (
      <Stack alignItems="center">
        <RequestErrorCard useImage itemName="Account" onRetry={retry} />
        <ChangeApiUrlButton />
      </Stack>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  return children;
};

export const RequireAdmin = ({ children }: RequireAuthProps): ReactElement => {
  const { isAdmin } = useAuth();
  return isAdmin ? children : <Navigate to="/" replace />;
};
