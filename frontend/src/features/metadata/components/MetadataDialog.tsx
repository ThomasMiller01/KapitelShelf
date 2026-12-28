import CheckIcon from "@mui/icons-material/Check";
import RemoveIcon from "@mui/icons-material/Remove";
import {
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  Grid,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import { type ReactElement, useEffect, useMemo, useState } from "react";

import { useMobile } from "../../../shared/hooks/useMobile";
import { useSetting } from "../../../shared/hooks/useSetting";
import {
  type MetadataDTO,
  MetadataSources,
} from "../../../lib/api/KapitelShelf.Api/api";
import { useAvailableMetadataSources } from "../hooks/api/useAvailableMetadataSources";
import { MetadataSourceToString } from "../utils/MetadataUtils";
import MetadataList from "./MetadataList";

// 600ms after user stops typing
const TITLE_REST_MS = 600;

const STORAGE_KEY = "metadata.selected.sources";
const STORAGE_DEFAULT_VALUE = [
  MetadataSources.NUMBER_0,
  MetadataSources.NUMBER_1,
  MetadataSources.NUMBER_2,
];

export interface MetadataDialogProps {
  open: boolean;
  title: string;
  onCancel: () => void;
  onConfirm: (metadata: MetadataDTO) => void;
}

const MetadataDialog = ({
  open,
  title: initialTitle,
  onCancel,
  onConfirm,
}: MetadataDialogProps): ReactElement => {
  const { isMobile } = useMobile();

  const [searchTitle, setSearchTitle] = useState(initialTitle);
  const [lockedInTitle, setLockedInTitle] = useState(initialTitle);

  // reset when title changes or dialog opens again
  useEffect(() => {
    if (open) {
      setSearchTitle(initialTitle);
      setLockedInTitle(initialTitle);
    }
  }, [open, initialTitle]);

  // lock in title, when user stops typing
  useEffect(() => {
    const handle = setTimeout(
      () => setLockedInTitle(searchTitle),
      TITLE_REST_MS
    );
    return (): void => clearTimeout(handle);
  }, [searchTitle]);

  const [selectedSources, setSelectedSources] = useSetting<number[]>(
    STORAGE_KEY,
    STORAGE_DEFAULT_VALUE
  );
  const handleSourceClick = (source: number): void => {
    setSelectedSources((prev) => {
      const updated = prev.includes(source)
        ? prev.filter((s) => s !== source)
        : [...prev, source];
      return updated;
    });
  };

  // google needs an api key, the other sources always work
  const { data: availableSources } = useAvailableMetadataSources(open);
  const googleAvailable =
    availableSources?.includes(MetadataSources.NUMBER_1) ?? false;
  const activeSources = useMemo(
    () =>
      selectedSources.filter(
        (source) => source !== MetadataSources.NUMBER_1 || googleAvailable
      ),
    [selectedSources, googleAvailable]
  );

  return (
    <Dialog
      open={open}
      onClose={onCancel}
      fullWidth
      maxWidth="xl"
      fullScreen={isMobile}
    >
      <DialogTitle>
        <Stack direction="row" alignItems="center" spacing={1} mb="10px">
          <Typography sx={{ whiteSpace: "nowrap" }}>Metadata for</Typography>
          <TextField
            variant="outlined"
            size="small"
            value={searchTitle}
            onChange={(e) => setSearchTitle(e.target.value)}
            fullWidth
          />
        </Stack>
        <Grid container spacing={1} mb="10px">
          {/* Amazon */}
          <MetadataSourceItem
            source={MetadataSources.NUMBER_2}
            selected={selectedSources.includes(MetadataSources.NUMBER_2)}
            onClick={() => handleSourceClick(MetadataSources.NUMBER_2)}
          />

          {/* Google */}
          <MetadataSourceItem
            source={MetadataSources.NUMBER_1}
            selected={activeSources.includes(MetadataSources.NUMBER_1)}
            disabledReason={
              googleAvailable
                ? undefined
                : "An administrator has to add a Google Books API key in the settings first."
            }
            onClick={() => handleSourceClick(MetadataSources.NUMBER_1)}
          />

          {/* OpenLibrary */}
          <MetadataSourceItem
            source={MetadataSources.NUMBER_0}
            selected={selectedSources.includes(MetadataSources.NUMBER_0)}
            onClick={() => handleSourceClick(MetadataSources.NUMBER_0)}
          />
        </Grid>
        <DialogContentText>
          Click on a book to import its metadata.
        </DialogContentText>
      </DialogTitle>
      <DialogContent
        sx={{ minHeight: "400px", px: isMobile ? "10px" : "24px" }}
      >
        <MetadataList
          title={lockedInTitle}
          onClick={onConfirm}
          sources={activeSources}
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onCancel}>Cancel</Button>
      </DialogActions>
    </Dialog>
  );
};

interface MetadataSourceItemProps {
  source: number;
  selected: boolean;
  // the source cannot be used, when set
  disabledReason?: string;
  onClick: () => void;
}

const MetadataSourceItem = ({
  source,
  selected,
  disabledReason,
  onClick,
}: MetadataSourceItemProps): ReactElement => (
  <Tooltip title={disabledReason}>
    {/* disabled elements do not trigger tooltips */}
    <span>
      <Chip
        icon={selected ? <CheckIcon /> : <RemoveIcon />}
        label={MetadataSourceToString[source]}
        onClick={onClick}
        disabled={disabledReason !== undefined}
        variant={selected ? "filled" : "outlined"}
        color="primary"
        size="small"
        sx={{ my: "4px !important" }}
      />
    </span>
  </Tooltip>
);

export default MetadataDialog;
