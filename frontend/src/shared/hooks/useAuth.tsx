import { useContext } from "react";

import type { AuthContextProps } from "../contexts/AuthProvider";
import { AuthContext } from "../contexts/AuthProvider";

// Custom hook for using the auth context
export const useAuth = (): AuthContextProps => {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth() must be used within an AuthProvider");
  }
  return ctx;
};
