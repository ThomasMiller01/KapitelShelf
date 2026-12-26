import VisibilityIcon from "@mui/icons-material/Visibility";
import VisibilityOffIcon from "@mui/icons-material/VisibilityOff";
import {
  Box,
  InputAdornment,
  TextField,
  type TextFieldProps,
} from "@mui/material";
import { type ReactElement, useState } from "react";
import {
  type Control,
  Controller,
  type FieldValues,
  type Path,
} from "react-hook-form";

import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";

type AuthTextFieldProps<T extends FieldValues> = {
  name: Path<T>;
  control: Control<T>;
} & Pick<
  TextFieldProps,
  | "label"
  | "type"
  | "autoComplete"
  | "autoFocus"
  | "disabled"
  | "helperText"
  | "select"
  | "children"
  | "slotProps"
>;

export const AuthTextField = <T extends FieldValues>({
  name,
  control,
  helperText,
  type,
  slotProps,
  ...props
}: AuthTextFieldProps<T>): ReactElement => {
  const [isVisible, setIsVisible] = useState(false);
  const isPassword = type === "password";
  const toggleLabel = isVisible ? "Hide" : "Show";

  return (
    <Controller
      name={name}
      control={control}
      render={({ field: { ref, ...field }, fieldState: { error } }) => (
        <TextField
          {...props}
          {...field}
          type={isPassword && isVisible ? "text" : type}
          slotProps={
            isPassword
              ? {
                  ...slotProps,
                  input: {
                    endAdornment: field.value && (
                      <InputAdornment position="end" sx={{ pr: 1 }}>
                        <IconButtonWithTooltip
                          tooltip={toggleLabel}
                          aria-label={`${toggleLabel} ${props.label}`}
                          edge="end"
                          disabled={props.disabled}
                          // keep the focus in the text field
                          onMouseDown={(event) => event.preventDefault()}
                          onClick={() => setIsVisible(!isVisible)}
                        >
                          {isVisible ? (
                            <VisibilityOffIcon />
                          ) : (
                            <VisibilityIcon />
                          )}
                        </IconButtonWithTooltip>
                      </InputAdornment>
                    ),
                  },
                }
              : slotProps
          }
          inputRef={ref}
          variant="filled"
          fullWidth
          sx={{
            transition: "opacity 0.2s",
            "&:has(.Mui-disabled)": { opacity: 0.45 },
            "& .Mui-disabled": { cursor: "not-allowed" },
            // edge has its own button to show the password
            "& input::-ms-reveal": { display: "none" },
          }}
          error={Boolean(error)}
          helperText={
            (helperText || error) && (
              <>
                {helperText && (
                  <Box component="span" display="block" color="text.secondary">
                    {helperText}
                  </Box>
                )}
                {error?.message}
              </>
            )
          }
        />
      )}
    />
  );
};
