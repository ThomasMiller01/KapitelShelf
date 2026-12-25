import AdminPanelSettingsIcon from "@mui/icons-material/AdminPanelSettings";
import BlockIcon from "@mui/icons-material/Block";
import PersonIcon from "@mui/icons-material/Person";
import type { ReactElement } from "react";

import type { AccountDTO } from "../../../lib/api/KapitelShelf.Api/api";

export const ACCOUNT_ROLES = [
  { value: "User", label: "User", icon: <PersonIcon /> },
  { value: "Admin", label: "Administrator", icon: <AdminPanelSettingsIcon /> },
];

export const NO_ACCESS = {
  value: "",
  label: "No access",
  icon: <BlockIcon />,
};

export const AccountRole = ({
  role,
}: AccountDTO): { label: string; icon: ReactElement } => {
  const { label, icon } =
    ACCOUNT_ROLES.find((x) => x.value === role) ?? NO_ACCESS;
  return { label, icon };
};

export const AccountStatus = (
  account: AccountDTO
): { label: string; color: "error" | "success" | "warning" } => {
  if (account.isDisabled) {
    return { label: "Disabled", color: "error" };
  }
  return account.role
    ? { label: "Active", color: "success" }
    : { label: "Waiting for approval", color: "warning" };
};
