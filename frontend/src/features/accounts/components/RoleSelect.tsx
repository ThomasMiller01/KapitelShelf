import { MenuItem } from "@mui/material";
import type { ReactElement } from "react";
import type { Control, FieldValues, Path } from "react-hook-form";

import { AuthTextField } from "../../auth/components/AuthTextField";
import { ACCOUNT_ROLES, NO_ACCESS } from "../utils/AccountUtils";
import { RoleLabel } from "./RoleLabel";

interface RoleSelectProps<T extends FieldValues> {
  name: Path<T>;
  control: Control<T>;
  allowNoAccess?: boolean;
  disabled?: boolean;
  helperText?: string;
}

export const RoleSelect = <T extends FieldValues>({
  allowNoAccess = false,
  ...props
}: RoleSelectProps<T>): ReactElement => (
  <AuthTextField
    {...props}
    label="Role"
    select
    // also show the selected option for "No access", which has an empty value
    slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
  >
    {(allowNoAccess ? [NO_ACCESS, ...ACCOUNT_ROLES] : ACCOUNT_ROLES).map(
      ({ value, label, icon }) => (
        <MenuItem key={value} value={value}>
          {/* the select also shows this content for the selected option */}
          <RoleLabel icon={icon} label={label} />
        </MenuItem>
      )
    )}
  </AuthTextField>
);
