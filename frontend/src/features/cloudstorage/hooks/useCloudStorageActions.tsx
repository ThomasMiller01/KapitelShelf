import { type ReactElement, useState } from "react";

import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import { useNotification } from "../../../shared/hooks/useNotification";
import { ConfigureCloudDirectoryDialog } from "../components/ConfigureCloudDirectory/ConfigureCloudDirectoryDialog";
import { CloudTypeToString } from "../utils/CloudStorageUtils";
import { useConfigureCloudDirectory } from "./api/useConfigureCloudDirectory";
import { useDeleteStorage } from "./api/useDeleteStorage";
import { useScanStorage } from "./api/useScanStorage";
import { useSyncStorage } from "./api/useSyncStorage";

interface CloudStorageActionsProps {
  cloudstorage: CloudStorageDTO;
  update: () => void;
  onDeleted?: () => void;
}

interface CloudStorageActions {
  syncStorage: () => void;
  scanStorage: () => void;
  changeDirectory: () => void;
  deleteStorage: () => void;
  // has to be rendered for the actions to work
  dialogs: ReactElement;
}

export const useCloudStorageActions = ({
  cloudstorage,
  update,
  onDeleted = update,
}: CloudStorageActionsProps): CloudStorageActions => {
  const { triggerNavigate } = useNotification();

  const [directoryDialogOpen, setDirectoryDialogOpen] = useState(false);
  const [deleteDialogOpen, setDeleteDialogOpen] = useState(false);

  const onTaskStarted = (operation: string, itemName: string): void => {
    update();
    triggerNavigate({ operation, itemName, url: "/settings/tasks" });
  };

  const provider = CloudTypeToString(cloudstorage.type);
  const { mutate: syncStorage } = useSyncStorage(() =>
    onTaskStarted("Started Storage Sync", provider)
  );
  const { mutate: scanStorage } = useScanStorage(() =>
    onTaskStarted("Started Storage Scan", provider)
  );
  const { mutate: configureDirectory } =
    useConfigureCloudDirectory(cloudstorage);
  const { mutate: deleteStorage } = useDeleteStorage(onDeleted);

  return {
    syncStorage: () => syncStorage(cloudstorage.id),
    scanStorage: () => scanStorage(cloudstorage.id),
    changeDirectory: () => setDirectoryDialogOpen(true),
    deleteStorage: () => setDeleteDialogOpen(true),
    dialogs: (
      <>
        <ConfigureCloudDirectoryDialog
          storageId={cloudstorage.id}
          open={directoryDialogOpen}
          onCancel={() => setDirectoryDialogOpen(false)}
          onConfirm={(directory) => {
            setDirectoryDialogOpen(false);
            configureDirectory(directory, {
              onSuccess: () =>
                onTaskStarted(`Downloading from ${provider}`, directory),
            });
          }}
          cloudType={cloudstorage.type}
        />
        <ConfirmDialog
          open={deleteDialogOpen}
          onCancel={() => setDeleteDialogOpen(false)}
          onConfirm={() => deleteStorage(cloudstorage.id)}
          title="Confirm to delete this cloud storage"
          description="Are you sure you want to delete this cloud storage? This action cannot be undone."
        />
      </>
    ),
  };
};
