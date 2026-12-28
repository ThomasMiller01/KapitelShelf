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
  Typography,
} from "@mui/material";
import type { ReactElement } from "react";

import type { ShelfDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../../shared/components/base/feedback/RequestErrorCard";
import { useUsersList } from "../../../user/hooks/api/useUsersList";
import { useShelfMutation } from "../../hooks/api/useShelfMutation";
import { ShelfProfileAvatar } from "../ShelfProfileAvatar";

interface ShareShelfDialogProps {
  shelf: ShelfDTO;
  onClose: () => void;
}

export const ShareShelfDialog = ({
  shelf,
  onClose,
}: ShareShelfDialogProps): ReactElement => {
  const { data: users, isLoading, isError, refetch } = useUsersList();
  const others = users?.filter((user) => user.id !== shelf.owner?.id);
  const memberIds = new Set(shelf.members?.map((member) => member.id));

  const { mutate: toggleMember, isPending } = useShelfMutation(
    "Sharing shelf",
    (api, userId, memberId: string) =>
      memberIds.has(memberId)
        ? api.shelvesShelfIdMembersMemberIdDelete(
            shelf.id ?? "",
            memberId,
            userId,
          )
        : api.shelvesShelfIdMembersMemberIdPut(
            shelf.id ?? "",
            memberId,
            userId,
          ),
  );

  return (
    <Dialog
      open
      onClose={onClose}
      fullWidth
      maxWidth="xs"
      slotProps={{ paper: { sx: { borderRadius: "20px" } } }}
    >
      <DialogTitle fontWeight={600}>Share {shelf.name}</DialogTitle>
      <DialogContent>
        <DialogContentText>
          Selected profiles can view this shelf and add, remove and reorder its
          series.
        </DialogContentText>
        {isLoading && <LoadingCard delayed itemName="Profiles" small />}
        {isError && (
          <RequestErrorCard itemName="profiles" onRetry={refetch} small />
        )}
        {others?.length === 0 && (
          <Typography mt={2}>There are no other profiles yet.</Typography>
        )}
        <List>
          {others?.map((user) => (
            <ListItem key={user.id} disablePadding>
              <ListItemButton
                disabled={isPending}
                sx={{ borderRadius: "12px" }}
                onClick={() => toggleMember(user.id ?? "")}
              >
                <ListItemAvatar>
                  <ShelfProfileAvatar user={user} size={40} />
                </ListItemAvatar>
                <ListItemText primary={user.username} />
                <Checkbox
                  edge="end"
                  checked={memberIds.has(user.id)}
                  tabIndex={-1}
                  disableRipple
                  slotProps={{
                    input: { "aria-label": `Share with ${user.username}` },
                  }}
                />
              </ListItemButton>
            </ListItem>
          ))}
        </List>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
    </Dialog>
  );
};
