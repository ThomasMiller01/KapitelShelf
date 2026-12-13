import ArrowForwardRoundedIcon from "@mui/icons-material/ArrowForwardRounded";
import {
  Alert,
  Box,
  Button,
  Divider,
  LinearProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { isAxiosError } from "axios";
import { type ReactElement, useEffect, useState } from "react";

import type { ReaderTranslationLanguage } from "../../../../shared/hooks/api/useTranslationLanguages";
import { useSetting } from "../../../../shared/hooks/useSetting";
import { useReaderTranslation } from "../../hooks/api/useReaderTranslation";

const PREFERRED_TARGET_KEY = "translation.preferred.target";
const PREFERRED_TARGET_DEFAULT = "en";

const MAX_SELECTION_LENGTH = 250;
const languageFieldSx = {
  flex: 1,
  minWidth: 0,
  "& .MuiOutlinedInput-root": { borderRadius: "999px" },
};

interface TranslationSectionProps {
  text: string;
  languages: ReaderTranslationLanguage[];
  bookLanguage?: string;
}

export const TranslationSection = ({
  text,
  languages,
  bookLanguage,
}: TranslationSectionProps): ReactElement => {
  // try to detect language from book, otherwise use "auto"
  const [source, setSource] = useState(() => {
    const language = bookLanguage?.trim().toLowerCase();
    return (
      languages.find(({ code }) => code.toLowerCase() === language)?.code ??
      languages.find(
        ({ code }) => code.toLowerCase() === language?.split("-")[0],
      )?.code ??
      "auto"
    );
  });

  const [preferredTarget] = useSetting<string>(
    PREFERRED_TARGET_KEY,
    PREFERRED_TARGET_DEFAULT,
  );
  const [target, setTarget] = useState(preferredTarget);
  useEffect(() => {
    setTarget(preferredTarget);
  }, [preferredTarget]);

  const sourceLanguages =
    source === "auto"
      ? languages
      : languages.filter(({ code }) => code === source);

  const targets = languages.filter(({ code }) =>
    sourceLanguages.some(
      (language) => language.code !== code && language.targets.includes(code),
    ),
  );

  const selectionTooLong = text.length > MAX_SELECTION_LENGTH;

  const translation = useReaderTranslation(
    { text, source, target },
    Boolean(target) && !selectionTooLong,
  );

  const errorStatus = isAxiosError(translation.error)
    ? translation.error.response?.status
    : undefined;
  let errorMessage = "Translation is unavailable. Try again.";
  if (errorStatus === 429) {
    errorMessage = "Too many translation requests. Try again in a moment.";
  } else if (errorStatus === 400) {
    errorMessage =
      "This text could not be translated with the selected languages. Try a different source language.";
  }

  if (selectionTooLong) {
    <TranslationSectionWrapper>
      <Alert severity="info">
        Select up to {MAX_SELECTION_LENGTH} characters to translate.
      </Alert>
    </TranslationSectionWrapper>;
  }

  return (
    <TranslationSectionWrapper>
      {/* Language Selection */}
      <Stack
        direction="row"
        spacing={1}
        alignItems="center"
        marginTop="5px !important"
      >
        {/* Source */}
        <TextField
          select
          size="small"
          sx={languageFieldSx}
          value={source}
          onChange={(event) => setSource(event.target.value)}
        >
          <MenuItem value="auto">Auto-detect</MenuItem>
          {languages.map(({ code, name }) => (
            <MenuItem key={code} value={code}>
              {name}
            </MenuItem>
          ))}
        </TextField>

        <ArrowForwardRoundedIcon
          aria-hidden="true"
          fontSize="small"
          sx={{ color: "text.secondary" }}
        />

        {/* Target */}
        <TextField
          select
          size="small"
          sx={languageFieldSx}
          value={target}
          disabled={!targets.length}
          onChange={(event) => setTarget(event.target.value)}
        >
          <MenuItem value="" disabled>
            Choose a language
          </MenuItem>
          {targets.map(({ code, name }) => (
            <MenuItem key={code} value={code}>
              {name}
            </MenuItem>
          ))}
        </TextField>
      </Stack>

      {/* No target languages available */}
      {!targets.length && (
        <Typography variant="body2" color="text.secondary">
          No target languages are available for this source.
        </Typography>
      )}

      {/* Original Text */}
      <Box pt={1.5}>
        <Typography
          color="text.primary"
          sx={{
            overflowWrap: "anywhere",
            whiteSpace: "pre-wrap",
          }}
        >
          {text}
        </Typography>
      </Box>

      <Divider />

      {/* Translation Progress */}
      {translation.isFetching && (
        <LinearProgress aria-label="Translating selected text" />
      )}

      {/* Translation Error */}
      {translation.isError && (
        <Alert
          severity="error"
          action={
            <Button
              color="inherit"
              size="small"
              onClick={() => void translation.refetch()}
            >
              Retry
            </Button>
          }
        >
          {errorMessage}
        </Alert>
      )}

      {/* Translated Text */}
      {translation.data && (
        <Typography
          role="status"
          variant="h6"
          sx={{
            overflowWrap: "anywhere",
            whiteSpace: "pre-wrap",
          }}
        >
          {translation.data.translatedText}
        </Typography>
      )}

      <Typography variant="caption" color="text.secondary">
        Translation from LibreTranslate
      </Typography>
    </TranslationSectionWrapper>
  );
};

const TranslationSectionWrapper: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  return (
    <Paper sx={{ bgcolor: "background.default", px: 1, py: 0.5 }}>
      <Stack
        spacing={1}
        sx={{
          p: { xs: 0.5, sm: 1 },
        }}
      >
        <Typography component="h2" variant="subtitle1" fontWeight="bold">
          Translation
        </Typography>
        {children}
      </Stack>
    </Paper>
  );
};
