import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import DownloadingIcon from "@mui/icons-material/Downloading";
import { Chip } from "@mui/material";

import { useEffect, useState } from "react";
import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useStorageDownloadStatus } from "../hooks/api/useStorageDownloadStatus";

interface CloudStorageDownloadStatusProps {
  cloudstorage: CloudStorageDTO;
}

export const CloudStorageDownloadStatus: React.FC<
  CloudStorageDownloadStatusProps
> = ({ cloudstorage }) => {
  const [downloadStatus, setDownloadStatus] = useState(
    cloudstorage.isDownloaded
  );

  // sync isDownloaded with parent, when the change directory button is clicked e.g.
  useEffect(() => {
    setDownloadStatus(cloudstorage.isDownloaded);
  }, [cloudstorage.isDownloaded]);

  const { data: isDownloaded } = useStorageDownloadStatus(
    cloudstorage.id,
    cloudstorage.cloudDirectory !== null && !downloadStatus
  );

  // sync isDownloaded with parent, when the change directory button is clicked e.g.
  useEffect(() => {
    if (isDownloaded === undefined || isDownloaded === null) {
      return;
    }

    setDownloadStatus(isDownloaded);
  }, [isDownloaded]);

  // download could not be started yet, first the cloud directory has to be set
  if (!cloudstorage.cloudDirectory) {
    return <Chip size="small" variant="outlined" label="Not downloaded" />;
  }

  if (downloadStatus) {
    return (
      <Chip
        size="small"
        variant="outlined"
        color="success"
        icon={<CheckCircleOutlineIcon />}
        label="Downloaded"
      />
    );
  }

  return (
    <Chip
      size="small"
      variant="outlined"
      color="info"
      icon={<DownloadingIcon />}
      label="Downloading ..."
    />
  );
};
