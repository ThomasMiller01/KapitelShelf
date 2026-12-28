import VisibilityIcon from "@mui/icons-material/Visibility";
import VisibilityOffIcon from "@mui/icons-material/VisibilityOff";
import { InputAdornment, TextField } from "@mui/material";
import React, { useEffect, useRef, useState } from "react";

import { IconButtonWithTooltip } from "../../../../shared/components/base/IconButtonWithTooltip";
import type { TypeSettingProps } from "./SettingItem";

export interface StringSettingProps extends TypeSettingProps {
  placeholder?: string;
  // hides the value, until the user wants to see it
  secret?: boolean;
}

export const StringSetting: React.FC<StringSettingProps> = ({
  setting,
  label,
  update,
  placeholder,
  secret = false,
  enabled,
}) => {
  const [isVisible, setIsVisible] = useState(false);
  const toggleLabel = isVisible ? "Hide" : "Show";

  const initialValue: string = (setting.value as string | undefined) ?? "";

  const [localValue, setLocalValue] = useState<string>(initialValue);
  const timeoutRef = useRef<number | undefined>(undefined);

  useEffect(() => {
    setLocalValue(initialValue);
  }, [initialValue]);

  const handleChange = (event: React.ChangeEvent<HTMLInputElement>): void => {
    const next = event.target.value;
    setLocalValue(next);

    if (timeoutRef.current !== undefined) {
      window.clearTimeout(timeoutRef.current);
    }

    timeoutRef.current = window.setTimeout(() => {
      update(next);
    }, 800);
  };

  return (
    <TextField
      size="small"
      variant="filled"
      hiddenLabel
      fullWidth
      value={localValue}
      placeholder={placeholder}
      onChange={handleChange}
      type={secret && !isVisible ? "password" : "text"}
      // stop the browser from filling in a saved login
      autoComplete={secret ? "new-password" : undefined}
      slotProps={{
        htmlInput: { "aria-label": label },
        input: {
          endAdornment: secret && localValue && (
            <InputAdornment position="end">
              <IconButtonWithTooltip
                tooltip={toggleLabel}
                aria-label={`${toggleLabel} ${label}`}
                edge="end"
                size="small"
                onClick={() => setIsVisible(!isVisible)}
              >
                {isVisible ? <VisibilityOffIcon /> : <VisibilityIcon />}
              </IconButtonWithTooltip>
            </InputAdornment>
          ),
        },
      }}
      // edge has its own button to show the password
      sx={{ "& input::-ms-reveal": { display: "none" } }}
      disabled={!enabled}
    />
  );
};
