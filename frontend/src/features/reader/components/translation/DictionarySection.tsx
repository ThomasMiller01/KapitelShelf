import {
  Alert,
  Button,
  LinearProgress,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import { useReaderMeaning } from "../../hooks/api/useReaderMeaning";

interface DictionarySectionProps {
  text: string;
  languages: string[];
  bookLanguage?: string;
}

export const DictionarySection = ({
  text,
  languages,
  bookLanguage,
}: DictionarySectionProps): ReactElement => {
  const [preferredLanguage, setPreferredLanguage] = useState(() => {
    const bookCode = bookLanguage?.trim().toLowerCase();
    return (
      languages.find((code) => code.toLowerCase() === bookCode) ??
      languages.find(
        (code) => code.toLowerCase() === bookCode?.split("-")[0],
      ) ??
      "en"
    );
  });
  const language =
    languages.find((code) => code === preferredLanguage) ?? languages[0] ?? "";
  const selectedWord = text.trim().replace(/^\p{P}+|\p{P}+$/gu, "");
  const word =
    selectedWord.length <= 100 &&
    /^\p{L}[\p{L}\p{M}'’\u002D]*$/u.test(selectedWord)
      ? selectedWord
      : "";
  const meaning = useReaderMeaning({ word, language });
  const names = new Intl.DisplayNames(undefined, { type: "language" });

  return (
    <Paper sx={{ bgcolor: "background.default", p: { xs: 1.5, sm: 2 } }}>
      <Stack spacing={1.5}>
        <Stack
          direction="row"
          spacing={2}
          alignItems="center"
          justifyContent="space-between"
        >
          <Typography component="h2" variant="subtitle1" fontWeight="bold">
            Dictionary
          </Typography>
          {word && (
            <TextField
              select
              size="small"
              value={language}
              onChange={(event) => setPreferredLanguage(event.target.value)}
              sx={{ minWidth: 140 }}
            >
              {languages.map((code) => (
                <MenuItem key={code} value={code}>
                  {code === "simple" ? "Simple English" : names.of(code)}
                </MenuItem>
              ))}
            </TextField>
          )}
        </Stack>
        {!word && (
          <Typography variant="body2" color="text.secondary">
            Select a single word to look up its meaning.
          </Typography>
        )}
        {meaning.isFetching && (
          <LinearProgress aria-label="Looking up word meaning" />
        )}
        {meaning.isError && (
          <Alert
            severity="error"
            action={
              <Button
                color="inherit"
                size="small"
                onClick={() => void meaning.refetch()}
              >
                Retry
              </Button>
            }
          >
            The dictionary is unavailable.
          </Alert>
        )}
        {meaning.data?.length === 0 && (
          <Typography variant="body2" color="text.secondary">
            No definition found in this dictionary.
          </Typography>
        )}
        {Boolean(meaning.data?.length) && (
          <>
            <Stack component="ul" spacing={0.75} sx={{ m: 0, pl: 2.5 }}>
              {meaning.data?.map(({ partOfSpeech, definition }) => (
                <Typography
                  component="li"
                  key={JSON.stringify([partOfSpeech, definition])}
                  variant="body2"
                >
                  {partOfSpeech && (
                    <Typography
                      component="span"
                      variant="body2"
                      color="text.secondary"
                      sx={{ fontStyle: "italic", mr: 1 }}
                    >
                      {partOfSpeech}
                    </Typography>
                  )}
                  {definition}
                </Typography>
              ))}
            </Stack>
            <Typography variant="caption" color="text.secondary">
              Definitions from Wiktionary
            </Typography>
          </>
        )}
      </Stack>
    </Paper>
  );
};
