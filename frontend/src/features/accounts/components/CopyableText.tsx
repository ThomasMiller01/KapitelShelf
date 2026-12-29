import ContentCopyIcon from "@mui/icons-material/ContentCopy";
import { InputAdornment, TextField } from "@mui/material";
import { type ReactElement, useState } from "react";

import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";

interface CopyableTextProps {
  label: string;
  value: string;
}

export const CopyableText = ({
  label,
  value,
}: CopyableTextProps): ReactElement => {
  const [copied, setCopied] = useState(false);

  const copy = async (): Promise<void> => {
    await navigator.clipboard.writeText(value);
    setCopied(true);
  };

  return (
    <TextField
      label={label}
      value={value}
      variant="filled"
      size="small"
      fullWidth
      onFocus={(event) => event.target.select()}
      slotProps={{
        input: {
          readOnly: true,
          // browsers only allow copying over https, otherwise the text can be selected
          endAdornment: window.isSecureContext && (
            <InputAdornment position="end">
              <IconButtonWithTooltip
                tooltip={copied ? "Copied" : "Copy"}
                aria-label={`Copy ${label}`}
                onClick={copy}
              >
                <ContentCopyIcon />
              </IconButtonWithTooltip>
            </InputAdornment>
          ),
        },
      }}
    />
  );
};
