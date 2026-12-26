import {
  FormControl,
  MenuItem,
  Select,
  type SelectChangeEvent,
} from "@mui/material";
import React from "react";

import type { TypeSettingProps } from "./SettingItem";

export type EnumSettingProps = TypeSettingProps & {
  options?: Array<{
    value: string;
    label: React.ReactNode;
    description?: React.ReactNode;
  }>;
};

export const EnumSetting: React.FC<EnumSettingProps> = ({
  setting,
  label,
  update,
  options,
  enabled,
}) => {
  const value: string = (setting.value as string | undefined) ?? "";

  const handleChange = (event: SelectChangeEvent<string>): void => {
    update(event.target.value);
  };

  return (
    <FormControl size="small" variant="filled" hiddenLabel fullWidth>
      <Select
        value={value}
        inputProps={{ "aria-label": label }}
        onChange={handleChange}
        disabled={!enabled}
      >
        {(options ?? []).map((o) => (
          <MenuItem key={o.value} value={o.value}>
            {o.label}
          </MenuItem>
        ))}
      </Select>
    </FormControl>
  );
};
