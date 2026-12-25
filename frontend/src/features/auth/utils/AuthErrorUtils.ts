import { isAxiosError } from "axios";

import type { IdentityError } from "../../../lib/api/KapitelShelf.Api/api";

/**
 * Get a readable message for a failed login, setup or account change.
 */
export const AuthErrorMessage = (error: Error): string => {
  if (!isAxiosError(error)) {
    return error.message;
  }

  if (!error.response) {
    return "KapitelShelf could not be reached. Please check your connection and try again.";
  }

  // rejected requests explain the reason
  const { data } = error.response;
  if (Array.isArray(data)) {
    const descriptions = (data as IdentityError[])
      .map((x) => x.description)
      .filter(Boolean);
    if (descriptions.length > 0) {
      return descriptions.join(" ");
    }
  }

  return "Something went wrong. Please try again later.";
};

/**
 * Get the error code of a rejected request, for example to show it on the login page.
 */
export const AuthErrorCode = (error: unknown): string => {
  const data: unknown = isAxiosError(error) ? error.response?.data : undefined;
  return (Array.isArray(data) && (data as IdentityError[])[0]?.code) || "Unknown";
};

interface LoginError {
  severity: "warning" | "error";
  message: string;
}

/**
 * Get the message for the error code of a failed external login.
 */
export const ExternalLoginError = (code: string | null): LoginError | null => {
  switch (code) {
    case null:
      return null;
    case "ApprovalPending":
      return {
        severity: "warning",
        message:
          "Your account is waiting for approval. You can log in once an administrator has approved it.",
      };
    case "AccountDisabled":
      return {
        severity: "error",
        message:
          "Your account is disabled. Please contact your administrator.",
      };
    case "DuplicateUserName":
      return {
        severity: "error",
        message:
          "Your username is already used by another account. Please contact your administrator.",
      };
    case "ExternalLoginFailed":
      return {
        severity: "error",
        message: "The login was cancelled or has expired. Please try again.",
      };
    default:
      return {
        severity: "error",
        message:
          "The login failed. Please try again or contact your administrator.",
      };
  }
};
