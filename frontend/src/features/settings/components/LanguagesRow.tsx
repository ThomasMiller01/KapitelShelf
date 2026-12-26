import { Chip, Stack } from "@mui/material";
import type { ReactElement } from "react";

import { SettingRow } from "./setting/SettingRow";

interface LanguagesRowProps {
  languages: string[];
}

export const LanguagesRow = ({ languages }: LanguagesRowProps): ReactElement => (
  <SettingRow
    label="Available languages"
    details={
      <Stack direction="row" flexWrap="wrap" gap={1}>
        {[...languages]
          .sort((a, b) => a.localeCompare(b))
          .map((language) => (
            <Chip
              key={language}
              label={language}
              variant="outlined"
              size="small"
            />
          ))}
      </Stack>
    }
  />
);
