import { Box, TextField, type TextFieldProps } from "@mui/material";
import type { ReactElement } from "react";
import {
  type Control,
  Controller,
  type FieldValues,
  type Path,
} from "react-hook-form";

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
  ...props
}: AuthTextFieldProps<T>): ReactElement => (
  <Controller
    name={name}
    control={control}
    render={({ field: { ref, ...field }, fieldState: { error } }) => (
      <TextField
        {...props}
        {...field}
        inputRef={ref}
        variant="filled"
        fullWidth
        sx={{
          transition: "opacity 0.2s",
          "&:has(.Mui-disabled)": { opacity: 0.45 },
          "& .Mui-disabled": { cursor: "not-allowed" },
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
