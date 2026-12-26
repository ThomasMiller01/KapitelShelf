import { Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";

interface OllamaModelLabelProps {
  model: string;
  hint: string;
}

export const OllamaModelLabel = ({
  model,
  hint,
}: OllamaModelLabelProps): ReactElement => (
  <Stack direction="row" spacing={1} alignItems="center">
    <Typography fontWeight="bold">{model}</Typography>
    <Typography>({hint})</Typography>
  </Stack>
);
