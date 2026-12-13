import {
  Box,
  Chip,
  Divider,
  Grid,
  Paper,
  Stack,
  Typography,
} from "@mui/material";

import { useMeaningLanguages } from "../../../shared/hooks/api/useDictionaryLanguages";

export const DictionarySettings: React.FC = () => {
  const { data: languages } = useMeaningLanguages();

  const dictionaryConfigured = (languages?.length ?? 0) > 0;

  return (
    <Paper sx={{ my: 2, py: 1.2, px: 2 }}>
      <Stack direction="row" spacing={2} alignItems="center">
        <Typography variant="h6">Dictionary</Typography>
        <Chip
          label={dictionaryConfigured ? "Available" : "Not Available"}
          color={dictionaryConfigured ? "success" : "error"}
          size="small"
        />
      </Stack>
      <Divider sx={{ mb: 2 }} />

      {dictionaryConfigured && (
        <Box>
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
              languages.sort().map((language) => (
                <Grid key={language}>
                  <Chip
                    label={language}
                    variant="filled"
                    color="secondary"
                    size="small"
                  />
                </Grid>
              ))}
          </Grid>
        </Box>
      )}
    </Paper>
  );
};
