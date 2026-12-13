import { Box, Stack, styled, SwipeableDrawer, Typography } from "@mui/material";
import { type ReactElement } from "react";

import type { ReaderTranslationLanguage } from "../../../../shared/hooks/api/useTranslationLanguages";
import {
  IsMobileApp,
  MOBILE_APP_BOTTOM_INSET,
} from "../../../../shared/utils/MobileUtils";
import { DictionarySection } from "./DictionarySection";
import { TranslationSection } from "./TranslationSection";

const Puller = styled("div")(({ theme }) => ({
  width: 30,
  height: 6,
  borderRadius: 3,
  backgroundColor: theme.palette.text.secondary,
  position: "absolute",
  top: 8,
  left: "calc(50% - 15px)",
}));

interface TranslationDialogProps {
  text: string;
  languages: ReaderTranslationLanguage[];
  dictionaryLanguages: string[];
  bookLanguage?: string;
  onClose: () => void;
}

export const TranslationDialog = ({
  text,
  languages,
  dictionaryLanguages,
  bookLanguage,
  onClose,
}: TranslationDialogProps): ReactElement => (
  <SwipeableDrawer
    open
    onOpen={() => {}}
    onClose={onClose}
    anchor="bottom"
    sx={{ zIndex: 1300 }}
    slotProps={{
      paper: {
        sx: {
          borderTopLeftRadius: 8,
          borderTopRightRadius: 8,
        },
      },
    }}
  >
    <Puller />
    <Box sx={{ p: 2, pb: 2, height: "100%", overflow: "auto" }}>
      {/* text to translate */}
      <Box display="flex" width="100%" justifyContent="center" my={2}>
        <Typography
          variant="caption"
          color="text.secondary"
          fontSize="1.2rem"
          fontWeight="bold"
        >
          {text}
        </Typography>
      </Box>

      <Stack spacing={2}>
        {dictionaryLanguages.length > 0 && (
          <DictionarySection
            text={text}
            languages={dictionaryLanguages}
            bookLanguage={bookLanguage}
          />
        )}
        {languages.length > 0 && (
          <TranslationSection
            text={text}
            languages={languages}
            bookLanguage={bookLanguage}
          />
        )}
      </Stack>
    </Box>

    {/* Bottom padding for mobile */}
    {IsMobileApp() && (
      <Box
        height={MOBILE_APP_BOTTOM_INSET}
        width="100%"
        bgcolor="background.paper"
      />
    )}
  </SwipeableDrawer>
);
