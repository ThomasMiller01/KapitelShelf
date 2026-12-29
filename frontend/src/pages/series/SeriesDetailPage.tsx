import AddLinkIcon from "@mui/icons-material/AddLink";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import LibraryAddIcon from "@mui/icons-material/LibraryAdd";
import MoreVertIcon from "@mui/icons-material/MoreVert";
import PlaylistAddIcon from "@mui/icons-material/PlaylistAdd";
import RemoveCircleOutlineIcon from "@mui/icons-material/RemoveCircleOutline";
import VisibilityIcon from "@mui/icons-material/Visibility";
import VisibilityOffIcon from "@mui/icons-material/VisibilityOff";
import {
  Box,
  Divider,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Rating,
} from "@mui/material";
import React, { type ReactElement, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";

import {
  RemoveFromLibraryDialog,
  useLibraryView,
  useUpdateLibrarySeries,
} from "../../features/library";
import {
  MergeSeriesDialog,
  SeriesBooksList,
  useDeleteSeries,
  useMergeSeries,
  useSeriesById,
} from "../../features/series";
import { AddToShelfDialog, SeriesShelves } from "../../features/shelves";
import {
  SeriesSupportsWatchlist,
  useAddSeriesToWatchlist,
  useRemoveSeriesFromWatchlist,
  useSeriesOnWatchlist,
} from "../../features/watchlist";
import type { SeriesDTO } from "../../lib/api/KapitelShelf.Api/api";
import ConfirmDialog from "../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";
import { IconButtonWithTooltip } from "../../shared/components/base/IconButtonWithTooltip";
import ItemAppBar from "../../shared/components/base/ItemAppBar";
import { useMobile } from "../../shared/hooks/useMobile";
import { useNotification } from "../../shared/hooks/useNotification";
import { useUserProfile } from "../../shared/hooks/useUserProfile";

const SeriesDetailPage = (): ReactElement => {
  const { seriesId } = useParams<{ seriesId: string }>();
  const { isMobile } = useMobile();
  const { profile } = useUserProfile();
  const { withView } = useLibraryView();

  const navigate = useNavigate();
  const { triggerNavigate } = useNotification();

  const { data: series, isLoading, isError, refetch } = useSeriesById(seriesId);
  const { data: isOnWatchlist } = useSeriesOnWatchlist(series);
  const { mutateAsync: deleteSeries } = useDeleteSeries(seriesId);
  const { mutateAsync: mergeSeries } = useMergeSeries(seriesId);
  const { mutateAsync: addSeriesToWatchlist } = useAddSeriesToWatchlist(
    seriesId,
    () =>
      triggerNavigate({
        operation: "Added series to watchlist",
        itemName: series?.name ?? "Series",
        url: "/watchlist",
      }),
  );
  const { mutateAsync: removeSeriesFromWatchlist } =
    useRemoveSeriesFromWatchlist(seriesId);

  const { mutate: updateLibrary, isPending: isUpdatingLibrary } =
    useUpdateLibrarySeries();
  const inLibrary =
    series?.libraries?.some((x) => x.id === profile?.id) ?? false;

  const [removeOpen, setRemoveOpen] = useState(false);
  const onUpdateLibrary = (add: boolean): void => {
    setRemoveOpen(false);
    updateLibrary({ seriesIds: [series?.id ?? ""], inLibrary: add });
  };

  const [deleteOpen, setDeleteOpen] = useState(false);
  const onDelete = async (): Promise<void> => {
    setDeleteOpen(false);

    await deleteSeries();

    // the previous page could be a deleted book
    navigate(withView("/library"), { replace: true });
  };

  const editUrl = withView(`/library/series/${seriesId}/edit`);

  const [shelvesOpen, setShelvesOpen] = useState(false);

  const [mergeSeriesOpen, setMergeSeriesOpen] = useState(false);
  const onMergeSeries = (series: SeriesDTO): void => {
    setMergeSeriesOpen(false);

    mergeSeries(series.id).then((_) =>
      navigate(withView(`/library/series/${series.id}`), { replace: true }),
    );
  };

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Series" showRandomFacts />;
  }

  if (isError) {
    return <RequestErrorCard useImage itemName="series" onRetry={refetch} />;
  }

  return (
    <Box>
      <ItemAppBar
        title={series?.name}
        fallbackUrl={withView("/library")}
        addons={[
          series?.rating ? (
            <Rating
              key="rating"
              value={series.rating / 2}
              max={5}
              precision={0.5}
              readOnly
              size="small"
              sx={{ ml: isMobile ? "10px !important" : 0 }}
            />
          ) : series?.calculatedRating ? (
            <Rating
              key="rating"
              value={series.calculatedRating / 2}
              max={5}
              precision={0.5}
              readOnly
              size="small"
              sx={{ ml: isMobile ? "10px !important" : 0 }}
            />
          ) : (
            <></>
          ),
        ]}
        actions={[
          !inLibrary && (
            <IconButtonWithTooltip
              key="library"
              tooltip="Add to my library"
              aria-label="Add to my library"
              disabled={isUpdatingLibrary}
              onClick={() => onUpdateLibrary(true)}
            >
              <LibraryAddIcon />
            </IconButtonWithTooltip>
          ),
          SeriesSupportsWatchlist(series) ? (
            <IconButtonWithTooltip
              tooltip={`${isOnWatchlist ? "Remove" : "Add"} series ${
                isOnWatchlist ? "from" : "to"
              } the watchlist`}
              onClick={
                isOnWatchlist
                  ? () => removeSeriesFromWatchlist()
                  : () => addSeriesToWatchlist()
              }
              key="watchlist"
            >
              {isOnWatchlist ? <VisibilityOffIcon /> : <VisibilityIcon />}
            </IconButtonWithTooltip>
          ) : (
            <React.Fragment key="no-watchlist" />
          ),
          <IconButtonWithTooltip
            tooltip="Add to shelf"
            onClick={() => setShelvesOpen(true)}
            key="shelves"
          >
            <PlaylistAddIcon />
          </IconButtonWithTooltip>,
          // on small screens in the options, because there is not enough space
          isMobile ? (
            <React.Fragment key="no-edit" />
          ) : (
            <IconButtonWithTooltip
              tooltip="Edit series"
              component={Link}
              to={editUrl}
              key="edit"
            >
              <EditIcon />
            </IconButtonWithTooltip>
          ),
          <OptionsMenu
            key="options"
            onEditSeriesClick={isMobile ? () => navigate(editUrl) : undefined}
            onMergeSeriesClick={() => setMergeSeriesOpen(true)}
            onRemoveSeriesClick={
              inLibrary ? () => setRemoveOpen(true) : undefined
            }
            onDeleteSeriesClick={() => setDeleteOpen(true)}
          />,
        ]}
      />
      {series?.id && <SeriesShelves seriesId={series.id} />}
      <SeriesBooksList seriesId={series?.id ?? ""} />
      <ConfirmDialog
        open={deleteOpen}
        onCancel={() => setDeleteOpen(false)}
        onConfirm={onDelete}
        title="Confirm to delete this series"
        description="Are you sure you want to delete this series? All its books are deleted for everyone, also from the libraries of other profiles. This action cannot be undone."
      />
      <RemoveFromLibraryDialog
        open={removeOpen}
        subject={`"${series?.name}"`}
        onCancel={() => setRemoveOpen(false)}
        onConfirm={() => onUpdateLibrary(false)}
      />
      {shelvesOpen && series && (
        <AddToShelfDialog
          series={series}
          onClose={() => setShelvesOpen(false)}
        />
      )}
      <MergeSeriesDialog
        series={series}
        open={mergeSeriesOpen}
        onCancel={() => setMergeSeriesOpen(false)}
        onConfirm={onMergeSeries}
      />
    </Box>
  );
};

interface OptionsMenuProps {
  onEditSeriesClick?: () => void;
  onMergeSeriesClick: () => void;
  // only if the series is in the library
  onRemoveSeriesClick?: () => void;
  onDeleteSeriesClick: () => void;
}

const OptionsMenu = ({
  onEditSeriesClick,
  onMergeSeriesClick,
  onRemoveSeriesClick,
  onDeleteSeriesClick,
}: OptionsMenuProps): ReactElement => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const open = Boolean(anchorEl);
  const handleClick = (event: React.MouseEvent<HTMLButtonElement>): void => {
    setAnchorEl(event.currentTarget);
  };
  const handleClose = (): void => {
    setAnchorEl(null);
  };

  return (
    <>
      <IconButtonWithTooltip tooltip="More options" onClick={handleClick}>
        <MoreVertIcon />
      </IconButtonWithTooltip>
      <Menu anchorEl={anchorEl} open={open} onClose={handleClose}>
        {onEditSeriesClick && (
          <OptionMenuItem
            text="Edit series"
            icon={<EditIcon />}
            onClick={() => {
              onEditSeriesClick();
              handleClose();
            }}
          />
        )}
        <OptionMenuItem
          text="Merge with Series"
          icon={<AddLinkIcon />}
          onClick={() => {
            onMergeSeriesClick();
            handleClose();
          }}
        />
        {onRemoveSeriesClick && (
          <OptionMenuItem
            text="Remove from my library"
            icon={<RemoveCircleOutlineIcon />}
            onClick={() => {
              onRemoveSeriesClick();
              handleClose();
            }}
          />
        )}
        <Divider />
        <OptionMenuItem
          text="Delete series"
          icon={<DeleteIcon />}
          onClick={() => {
            onDeleteSeriesClick();
            handleClose();
          }}
        />
      </Menu>
    </>
  );
};

interface OptionMenuItemProps {
  text: string;
  icon?: ReactElement;
  onClick: () => void;
}

const OptionMenuItem = ({
  text,
  icon,
  onClick,
}: OptionMenuItemProps): ReactElement => (
  <MenuItem onClick={onClick}>
    {icon && <ListItemIcon>{icon}</ListItemIcon>}
    <ListItemText>{text}</ListItemText>
  </MenuItem>
);

export default SeriesDetailPage;
