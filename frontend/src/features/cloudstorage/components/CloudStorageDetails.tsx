import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import SearchIcon from "@mui/icons-material/Search";
import SyncIcon from "@mui/icons-material/Sync";
import {
  Alert,
  Box,
  Button,
  Chip,
  Divider,
  Grid,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import type { ReactElement } from "react";

import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import ItemAppBar from "../../../shared/components/base/ItemAppBar";
import { Property } from "../../../shared/components/base/Property";
import { useCloudStorageActions } from "../hooks/useCloudStorageActions";
import { CloudTypeToString } from "../utils/CloudStorageUtils";
import { CloudStorageDownloadStatus } from "./CloudStorageDownloadStatus";
import { CloudStorageHeader } from "./CloudStorageHeader";
import { FailedImportsList } from "./FailedImportsList";

interface CloudStorageDetailsProps {
  cloudstorage: CloudStorageDTO;
  startOAuthFlow: () => void;
  update: () => void;
  onDeleted: () => void;
}

export const CloudStorageDetails = ({
  cloudstorage,
  startOAuthFlow,
  update,
  onDeleted,
}: CloudStorageDetailsProps): ReactElement => {
  const { dialogs, ...actions } = useCloudStorageActions({
    cloudstorage,
    update,
    onDeleted,
  });

  return (
    <Box>
      <ItemAppBar
        title={`${CloudTypeToString(cloudstorage.type)} Storage`}
        backTooltip="Go to cloud storages"
        backUrl="/settings/cloudstorages"
        actions={[
          <IconButtonWithTooltip
            key="delete"
            tooltip="Delete Storage"
            onClick={actions.deleteStorage}
          >
            <DeleteIcon />
          </IconButtonWithTooltip>,
        ]}
      />
      <Stack spacing={3} padding={{ xs: "10px", sm: "24px" }}>
        {/* the next step, if the storage is not set up yet */}
        {cloudstorage.needsReAuthentication ? (
          <Alert
            severity="error"
            action={
              <Button color="inherit" size="small" onClick={startOAuthFlow}>
                Re-Authenticate
              </Button>
            }
          >
            KapitelShelf has no access to this storage. Authenticate again to
            continue syncing.
          </Alert>
        ) : (
          !cloudstorage.cloudDirectory && (
            <Alert
              severity="warning"
              action={
                <Button
                  color="inherit"
                  size="small"
                  onClick={actions.changeDirectory}
                >
                  Select Directory
                </Button>
              }
            >
              Select the directory that contains your books.
            </Alert>
          )
        )}

        <Paper variant="outlined" sx={{ overflow: "hidden" }}>
          <CloudStorageHeader cloudstorage={cloudstorage}>
            {/* on small screens below the owner, so the name is not cut off */}
            <Stack
              direction="row"
              gap={1}
              sx={{
                width: { xs: "100%", sm: "auto" },
                "& > *": { flex: { xs: 1, sm: "none" } },
              }}
            >
              <Button
                variant="contained"
                size="small"
                startIcon={<SyncIcon />}
                onClick={actions.syncStorage}
              >
                Sync
              </Button>
              <Button
                variant="outlined"
                size="small"
                startIcon={<SearchIcon />}
                onClick={actions.scanStorage}
              >
                Scan
              </Button>
            </Stack>
          </CloudStorageHeader>
          <Divider />
          <Grid container spacing={2} sx={{ p: 2 }}>
            <Grid size={{ xs: 12, md: 4 }}>
              <Property label="Directory">
                <Stack direction="row" gap={0.5} alignItems="center">
                  <Typography sx={{ overflowWrap: "anywhere" }}>
                    {cloudstorage.cloudDirectory ?? "-"}
                  </Typography>
                  <IconButtonWithTooltip
                    tooltip="Change Directory"
                    onClick={actions.changeDirectory}
                    disabled={cloudstorage.needsReAuthentication}
                    size="small"
                    sx={{ my: -0.5 }}
                  >
                    <EditIcon fontSize="small" />
                  </IconButtonWithTooltip>
                </Stack>
              </Property>
            </Grid>
            <Grid size={{ xs: 6, md: 4 }}>
              <Property label="Download">
                <CloudStorageDownloadStatus cloudstorage={cloudstorage} />
              </Property>
            </Grid>
            <Grid size={{ xs: 6, md: 4 }}>
              <Property label="Authentication">
                <Chip
                  size="small"
                  variant="outlined"
                  color={
                    cloudstorage.needsReAuthentication ? "error" : "success"
                  }
                  label={
                    cloudstorage.needsReAuthentication
                      ? "Required"
                      : "Authenticated"
                  }
                />
              </Property>
            </Grid>
          </Grid>
        </Paper>
        <FailedImportsList storageId={cloudstorage.id ?? ""} />
        {dialogs}
      </Stack>
    </Box>
  );
};
