import { Box, Typography } from "@mui/material";
import { type ReactElement, useState } from "react";
import { useNavigate } from "react-router-dom";

import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { useShelfById } from "../hooks/api/useShelfById";
import { useShelfMutation } from "../hooks/api/useShelfMutation";
import { IsShelfOwner, IsShelfShared } from "../utils/ShelfUtils";
import { ShareShelfDialog } from "./dialogs/ShareShelfDialog";
import { ShelfDialog } from "./dialogs/ShelfDialog";
import { type ShelfAction, ShelfHeader } from "./ShelfHeader";
import { ShelfSeriesList } from "./ShelfSeriesList";

interface ShelfDetailsProps {
  shelfId: string;
}

export const ShelfDetails = ({ shelfId }: ShelfDetailsProps): ReactElement => {
  const navigate = useNavigate();
  const { profile } = useUserProfile();
  const { data: shelf, isLoading, isError, refetch } = useShelfById(shelfId);

  const [organize, setOrganize] = useState(false);
  const [openDialog, setOpenDialog] = useState<ShelfAction>();
  const closeDialog = (): void => setOpenDialog(undefined);

  const { mutate: deleteShelf } = useShelfMutation(
    "Deleting shelf",
    (api, userId, _: void) => api.shelvesShelfIdDelete(shelfId, userId),
    true,
  );
  const { mutate: leaveShelf } = useShelfMutation(
    "Leaving shelf",
    (api, userId, _: void) =>
      api.shelvesShelfIdMembersMemberIdDelete(shelfId, userId ?? "", userId),
    true,
  );
  const goToOverview = { onSuccess: () => navigate("/library/shelves") };

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Shelf" showRandomFacts />;
  }

  if (isError || shelf === undefined) {
    return (
      <RequestErrorCard
        useImage
        itemName="shelf"
        subtitle="It may have been deleted or is no longer shared with you."
        onRetry={refetch}
        secondAction={() => navigate("/library/shelves")}
        secondActionText="Go to shelves"
      />
    );
  }

  const isOwner = IsShelfOwner(shelf, profile?.id);
  const isShared = IsShelfShared(shelf);

  return (
    <Box>
      <ShelfHeader
        shelf={shelf}
        isOwner={isOwner}
        organize={organize}
        onOrganizeChange={setOrganize}
        onAction={setOpenDialog}
      />

      {organize && (
        <Typography variant="body2" color="text.secondary" px="24px" pt={2}>
          Drag series to change their order. On touchscreens, press and hold
          first.
        </Typography>
      )}

      <ShelfSeriesList shelfId={shelfId} organize={organize} />

      {openDialog === "edit" && (
        <ShelfDialog shelf={shelf} onClose={closeDialog} />
      )}
      {openDialog === "share" && (
        <ShareShelfDialog shelf={shelf} onClose={closeDialog} />
      )}
      <ConfirmDialog
        open={openDialog === "delete"}
        onCancel={closeDialog}
        onConfirm={() => {
          closeDialog();
          deleteShelf(undefined, goToOverview);
        }}
        title="Confirm to delete this shelf"
        description={`Are you sure you want to delete this shelf${
          isShared ? " for all members" : ""
        }? Its series and books stay in your library. This action cannot be undone.`}
      />
      <ConfirmDialog
        open={openDialog === "leave"}
        onCancel={closeDialog}
        onConfirm={() => {
          closeDialog();
          leaveShelf(undefined, goToOverview);
        }}
        title="Confirm to leave this shelf"
        description={`Are you sure you want to leave this shelf? Only ${shelf.owner?.username} can add you again.`}
        confirmText="Leave"
      />
    </Box>
  );
};
