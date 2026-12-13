import {
  Alert,
  Button,
  LinearProgress,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement } from "react";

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
  const bookCode = bookLanguage?.trim().toLowerCase();
  const language =
    languages.find((code) => code.toLowerCase() === bookCode) ??
    languages.find((code) => code.toLowerCase() === bookCode?.split("-")[0]) ??
    "auto";

  const selectedWord = text.trim().replace(/^\p{P}+|\p{P}+$/gu, "");
  const word =
    selectedWord.length <= 100 &&
    /^\p{L}[\p{L}\p{M}'’\u002D]*$/u.test(selectedWord)
      ? selectedWord
      : "";
  const meaning = useReaderMeaning({ word, language });

  return (
    <Paper
      sx={{
        bgcolor: "background.default",
        px: 1,
        py: 0.5,
      }}
    >
      <Stack
        spacing={1.5}
        sx={{
          p: { xs: 0.5, sm: 1 },
        }}
      >
        <Stack
          direction="row"
          spacing={2}
          alignItems="center"
          justifyContent="space-between"
        >
          <Typography component="h2" variant="subtitle1" fontWeight="bold">
            Dictionary
          </Typography>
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
            No definition found. Try choosing a dictionary language.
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
