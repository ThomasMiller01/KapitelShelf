import AddIcon from "@mui/icons-material/Add";
import TuneIcon from "@mui/icons-material/Tune";
import { Box, Button, Paper, Stack, Typography } from "@mui/material";
import { type ReactElement, type ReactNode, useState } from "react";

import type {
  CloudTypeDTO,
  ConfigureCloudDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { useConfigureStorage } from "../hooks/api/useConfigureStorage";
import { useListStorages } from "../hooks/api/useListStorages";
import { useStorageConfigured } from "../hooks/api/useSorageConfigured";
import { CloudTypeToString } from "../utils/CloudStorageUtils";
import { CloudProviderBadge } from "./CloudProviderBadge";
import { CloudStorageCard } from "./CloudStoragesCard";
import { ConfigureCloudConfigurationDialog } from "./ConfigureCloudConfiguration/ConfigureCloudConfigurationDialog";

interface CloudProviderSectionProps {
  cloudType: CloudTypeDTO;
  startOAuthFlow: () => void;
}

/**
 * One cloud provider with all its connected storages.
 */
export const CloudProviderSection = ({
  cloudType,
  startOAuthFlow,
}: CloudProviderSectionProps): ReactElement => {
  const [configureDialogOpen, setConfigureDialogOpen] = useState(false);
  const provider = CloudTypeToString(cloudType);

  const configured = useStorageConfigured(cloudType);
  const storages = useListStorages(cloudType);
  const { mutate: configure } = useConfigureStorage(cloudType, () =>
    configured.refetch()
  );

  const count = storages.data?.length ?? 0;
  const isLoading = configured.isLoading || storages.isLoading;
  const isError = configured.isError || storages.isError;
  const isReady = !isLoading && !isError;

  const getStatus = (): string => {
    if (!isReady) {
      return "";
    }
    if (!configured.data) {
      return "Not configured";
    }
    return count === 1 ? "1 storage" : `${count} storages`;
  };

  const renderContent = (): ReactElement => {
    if (isLoading) {
      return <LoadingCard delayed itemName={`${provider} Storage`} small />;
    }

    if (isError) {
      return (
        <RequestErrorCard
          itemName={`${provider} storage`}
          onRetry={() => {
            configured.refetch();
            storages.refetch();
          }}
          small
        />
      );
    }

    if (!configured.data) {
      return (
        <EmptyProvider text={`Configure ${provider} to connect your storage.`}>
          <Button
            variant="contained"
            size="small"
            startIcon={<TuneIcon />}
            onClick={() => setConfigureDialogOpen(true)}
          >
            Configure
          </Button>
        </EmptyProvider>
      );
    }

    if (count === 0) {
      return (
        <EmptyProvider text="Add a storage to import your books from it.">
          <Button
            variant="contained"
            size="small"
            startIcon={<AddIcon />}
            onClick={() => startOAuthFlow()}
          >
            Add Storage
          </Button>
        </EmptyProvider>
      );
    }

    return (
      <Box
        sx={{
          display: "grid",
          gap: 2,
          gridTemplateColumns:
            "repeat(auto-fill, minmax(min(100%, 320px), 1fr))",
        }}
      >
        {storages.data?.map((cloudstorage) => (
          <CloudStorageCard
            key={cloudstorage.id}
            cloudstorage={cloudstorage}
            startOAuthFlow={startOAuthFlow}
            update={() => storages.refetch()}
          />
        ))}
      </Box>
    );
  };

  return (
    <Box component="section" aria-label={`${provider} storages`}>
      <Stack direction="row" gap={1.5} alignItems="center" mb={2}>
        <CloudProviderBadge type={cloudType} />
        <Box sx={{ flexGrow: 1, minWidth: 0 }}>
          <Typography variant="h6" lineHeight={1.3} noWrap>
            {provider}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {getStatus()}
          </Typography>
        </Box>
        {isReady && configured.data && (
          <Stack direction="row" gap={0.5} alignItems="center">
            {/* most users only need one storage */}
            {count > 0 && (
              <Button
                size="small"
                color="inherit"
                startIcon={<AddIcon />}
                onClick={() => startOAuthFlow()}
                sx={{ color: "text.secondary" }}
              >
                Add Storage
              </Button>
            )}
            <IconButtonWithTooltip
              tooltip={`Configure ${provider}`}
              onClick={() => setConfigureDialogOpen(true)}
              size="small"
            >
              <TuneIcon fontSize="small" />
            </IconButtonWithTooltip>
          </Stack>
        )}
      </Stack>
      {renderContent()}
      <ConfigureCloudConfigurationDialog
        open={configureDialogOpen}
        onCancel={() => setConfigureDialogOpen(false)}
        onConfirm={(configuration: ConfigureCloudDTO) => {
          configure(configuration);
          setConfigureDialogOpen(false);
        }}
        cloudType={cloudType}
      />
    </Box>
  );
};

interface EmptyProviderProps {
  text: string;
  children: ReactNode;
}

const EmptyProvider = ({
  text,
  children,
}: EmptyProviderProps): ReactElement => (
  <Paper
    variant="outlined"
    sx={{
      display: "flex",
      flexWrap: "wrap",
      alignItems: "center",
      justifyContent: "space-between",
      gap: 2,
      p: 2,
    }}
  >
    <Typography color="text.secondary">{text}</Typography>
    {children}
  </Paper>
);
