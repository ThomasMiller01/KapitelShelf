import {
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  List,
  ListItem,
  ListItemAvatar,
  ListItemButton,
  ListItemText,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { CloudStorageDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { ShelfProfileAvatar } from "../../shelves/components/ShelfProfileAvatar";
import { useUsersList } from "../../user/hooks/api/useUsersList";
import { useSetStorageProfiles } from "../hooks/api/useSetStorageProfiles";

interface StorageProfilesDialogProps {
  cloudstorage: CloudStorageDTO;
  onClose: () => void;
}

/**
 * Select the profiles whose libraries receive the books of a storage.
 */
export const StorageProfilesDialog = ({
  cloudstorage,
  onClose,
}: StorageProfilesDialogProps): ReactElement => {
  const { data: users, isLoading, isError, refetch } = useUsersList();
  const { mutate: setProfiles, isPending } = useSetStorageProfiles(
    cloudstorage.id ?? "",
  );

  const [selected, setSelected] = useState(
    () => cloudstorage.profiles?.map((x) => x.id ?? "") ?? [],
  );
  const toggle = (id: string): void =>
    setSelected((ids) =>
      ids.includes(id) ? ids.filter((x) => x !== id) : [...ids, id],
    );

  return (
    <Dialog
      open
      onClose={onClose}
      fullWidth
      maxWidth="xs"
      slotProps={{ paper: { sx: { borderRadius: "20px" } } }}
    >
      <DialogTitle fontWeight={600}>Add books to libraries</DialogTitle>
      <DialogContent>
        <DialogContentText>
          New series from this storage are added to the libraries of the
          selected profiles. Series that are already imported don&apos;t change.
        </DialogContentText>
        {isLoading && <LoadingCard delayed itemName="Profiles" small />}
        {isError && (
          <RequestErrorCard itemName="profiles" onRetry={refetch} small />
        )}
        <List>
          {users?.map((user) => (
            <ListItem key={user.id} disablePadding>
              <ListItemButton
                sx={{ borderRadius: "12px" }}
                onClick={() => toggle(user.id ?? "")}
              >
                <ListItemAvatar>
                  <ShelfProfileAvatar user={user} size={40} />
                </ListItemAvatar>
                <ListItemText primary={user.username} />
                <Checkbox
                  edge="end"
                  checked={selected.includes(user.id ?? "")}
                  tabIndex={-1}
                  disableRipple
                  slotProps={{
                    input: { "aria-label": `Add books to ${user.username}` },
                  }}
                />
              </ListItemButton>
            </ListItem>
          ))}
        </List>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button
          variant="contained"
          disabled={selected.length === 0 || isPending}
          onClick={() => setProfiles(selected, { onSuccess: onClose })}
        >
          Save
        </Button>
      </DialogActions>
    </Dialog>
  );
};
