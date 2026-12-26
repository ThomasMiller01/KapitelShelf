import { Stack, Tooltip } from "@mui/material";
import type { ReactElement } from "react";

interface RoleLabelProps {
  icon: ReactElement;
  label: string;
  iconOnly?: boolean;
}

export const RoleLabel = ({
  icon,
  label,
  iconOnly = false,
}: RoleLabelProps): ReactElement => (
  <Stack
    direction="row"
    spacing={1}
    alignItems="center"
    sx={{ "& svg": { fontSize: "1.25rem", color: "text.secondary" } }}
  >
    {iconOnly ? (
      <Tooltip title={label} enterTouchDelay={0}>
        <Stack role="img" aria-label={label}>
          {icon}
        </Stack>
      </Tooltip>
    ) : (
      <>
        {icon}
        <span>{label}</span>
      </>
    )}
  </Stack>
);
