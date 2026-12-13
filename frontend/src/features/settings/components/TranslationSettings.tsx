import { Chip, Divider, Grid, Paper, Stack, Typography } from "@mui/material";

import { useTranslationLanguages } from "../../../shared/hooks/api/useTranslationLanguages";
import { useSetting } from "../../../shared/hooks/useSetting";
import { EnumSetting } from "./EnumSetting";

const PREFERRED_TARGET_KEY = "translation.preferred.target";
const PREFERRED_TARGET_DEFAULT = "en";

export const TranslationSettings: React.FC = () => {
  // [user setting] preferred target language
  const [preferredTarget, setPreferredTarget] = useSetting<string>(
    PREFERRED_TARGET_KEY,
    PREFERRED_TARGET_DEFAULT,
  );

  const { data: languages } = useTranslationLanguages();

  const translationConfigured = (languages?.length ?? 0) > 0;

  return (
    <Paper sx={{ my: 2, py: 1.2, px: 2 }}>
      <Stack direction="row" spacing={2} alignItems="center">
        <Typography variant="h6">Translations</Typography>
        <Chip
          label={translationConfigured ? "Available" : "Not Available"}
          color={translationConfigured ? "success" : "error"}
          size="small"
        />
      </Stack>
      <Divider sx={{ mb: 2 }} />

      {translationConfigured && (
        <>
          {/* Preferred Target */}
          <Stack
            direction={{ xs: "column", md: "row" }}
            alignItems={{ xs: "start", md: "center" }}
            spacing={{ xs: 1, md: 1.5 }}
            sx={{ my: "10px" }}
          >
            <EnumSetting
              setting={{
                key: PREFERRED_TARGET_KEY,
                value: preferredTarget,
              }}
              label="Preferred Target"
              update={setPreferredTarget}
              description="Select the language the reader translates selected text into."
              options={languages?.map((language) => ({
                label: language.name,
                value: language.code,
              }))}
              enabled
            />
            <Typography
              variant="subtitle2"
              color={"primary"}
              sx={{ mt: "3px !important" }}
            >
              Select the language the reader translates selected text into.
            </Typography>
          </Stack>

          {/* Configured languages */}
          <Typography
            variant="subtitle1"
            color={"primary"}
            sx={{ mt: 2.5, mb: 0.5 }}
          >
            Available languages
          </Typography>
          <Grid container spacing={1}>
            {languages &&
              languages
                .sort((a, b) =>
                  a.name > b.name ? 1 : b.name > a.name ? -1 : 0,
                )
                .map((language) => (
                  <Grid key={language.code}>
                    <Chip
                      label={language.name}
                      variant="filled"
                      color="secondary"
                      size="small"
                    />
                  </Grid>
                ))}
          </Grid>
        </>
      )}
    </Paper>
  );
};
