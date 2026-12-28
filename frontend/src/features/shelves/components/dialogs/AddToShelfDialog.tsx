import AddIcon from "@mui/icons-material/Add";
import ShelvesIcon from "@mui/icons-material/Shelves";
import {
  Box,
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  List,
  ListItem,
  ListItemAvatar,
  ListItemButton,
  ListItemText,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { SeriesDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../../shared/components/base/feedback/RequestErrorCard";
import { useUserProfile } from "../../../../shared/hooks/useUserProfile";
import { useShelfMutation } from "../../hooks/api/useShelfMutation";
import { useShelves } from "../../hooks/api/useShelves";
import { IsShelfOwner } from "../../utils/ShelfUtils";
import { ShelfBackdrop } from "../ShelfCovers";
import { ShelfDialog } from "./ShelfDialog";

interface AddToShelfDialogProps {
  series: SeriesDTO;
  onClose: () => void;
}

export const AddToShelfDialog = ({
  series,
  onClose,
}: AddToShelfDialogProps): ReactElement => {
  const { profile } = useUserProfile();
  const [createOpen, setCreateOpen] = useState(false);

  const shelves = useShelves();
  const seriesShelves = useShelves(series.id);
  const selectedIds = new Set(seriesShelves.data?.map((shelf) => shelf.id));

  const { mutate: addToShelf, isPending: isAdding } = useShelfMutation(
    "Adding series to shelf",
    (api, userId, shelfId: string) =>
      api.shelvesShelfIdSeriesSeriesIdPut(shelfId, series.id ?? "", userId),
  );
  const { mutate: removeFromShelf, isPending: isRemoving } = useShelfMutation(
    "Removing series from shelf",
    (api, userId, shelfId: string) =>
      api.shelvesShelfIdSeriesSeriesIdDelete(shelfId, series.id ?? "", userId),
  );

  const isLoading = shelves.isLoading || seriesShelves.isLoading;
  const isError = shelves.isError || seriesShelves.isError;

  return (
    <Dialog
      open
      onClose={onClose}
      fullWidth
      maxWidth="xs"
      slotProps={{ paper: { sx: { borderRadius: "20px" } } }}
    >
      <DialogTitle fontWeight={600}>Shelves of {series.name}</DialogTitle>
      <DialogContent>
        {isLoading && <LoadingCard delayed itemName="Shelves" small />}
        {isError && (
          <RequestErrorCard
            itemName="shelves"
            onRetry={() => {
              void shelves.refetch();
              void seriesShelves.refetch();
            }}
            small
          />
        )}
        {!isLoading && !isError && (
          <>
            {shelves.data?.length === 0 && (
              <Typography>
                You don't have any shelves yet. Create one to add this series.
              </Typography>
            )}
            <List>
              {shelves.data?.map((shelf) => {
                const selected = selectedIds.has(shelf.id);
                return (
                  <ListItem key={shelf.id} disablePadding>
                    <ListItemButton
                      disabled={isAdding || isRemoving}
                      sx={{ borderRadius: "12px" }}
                      onClick={() =>
                        selected
                          ? removeFromShelf(shelf.id ?? "")
                          : addToShelf(shelf.id ?? "")
                      }
                    >
                      <ListItemAvatar>
                        <Box
                          sx={{
                            position: "relative",
                            overflow: "hidden",
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            width: 44,
                            height: 44,
                            borderRadius: "10px",
                          }}
                        >
                          <ShelfBackdrop shelf={shelf} />
                          <ShelvesIcon
                            fontSize="small"
                            sx={{ position: "relative" }}
                          />
                        </Box>
                      </ListItemAvatar>
                      <ListItemText
                        primary={shelf.name}
                        secondary={`${shelf.totalSeries} series${
                          IsShelfOwner(shelf, profile?.id)
                            ? ""
                            : ` · Shared by ${shelf.owner?.username}`
                        }`}
                      />
                      <Checkbox
                        edge="end"
                        checked={selected}
                        tabIndex={-1}
                        disableRipple
                        slotProps={{
                          input: { "aria-label": shelf.name ?? "" },
                        }}
                      />
                    </ListItemButton>
                  </ListItem>
                );
              })}
            </List>
            <Button startIcon={<AddIcon />} onClick={() => setCreateOpen(true)}>
              New shelf
            </Button>
          </>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
      {createOpen && (
        <ShelfDialog
          onSaved={(shelf) => addToShelf(shelf.id ?? "")}
          onClose={() => setCreateOpen(false)}
        />
      )}
    </Dialog>
  );
};
