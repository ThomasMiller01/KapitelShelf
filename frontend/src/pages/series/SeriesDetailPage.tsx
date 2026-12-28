import AddLinkIcon from "@mui/icons-material/AddLink";
import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import MoreVertIcon from "@mui/icons-material/MoreVert";
import PlaylistAddIcon from "@mui/icons-material/PlaylistAdd";
import VisibilityIcon from "@mui/icons-material/Visibility";
import VisibilityOffIcon from "@mui/icons-material/VisibilityOff";
import {
  Box,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Rating,
} from "@mui/material";
import React, { type ReactElement, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";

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

const SeriesDetailPage = (): ReactElement => {
  const { seriesId } = useParams<{ seriesId: string }>();
  const { isMobile } = useMobile();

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

  const [deleteOpen, setDeleteOpen] = useState(false);
  const onDelete = async (): Promise<void> => {
    setDeleteOpen(false);

    await deleteSeries();

    navigate("/library");
  };

  const [shelvesOpen, setShelvesOpen] = useState(false);

  const [mergeSeriesOpen, setMergeSeriesOpen] = useState(false);
  const onMergeSeries = (series: SeriesDTO): void => {
    setMergeSeriesOpen(false);

    mergeSeries(series.id).then((_) =>
      navigate(`/library/series/${series.id}`),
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
        backTooltip="Go to library"
        backUrl="/library"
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
          <IconButtonWithTooltip
            tooltip="Edit series"
            component={Link}
            to={`/library/series/${series?.id}/edit`}
            key="edit"
          >
            <EditIcon />
          </IconButtonWithTooltip>,
          <OptionsMenu
            key="options"
            onMergeSeriesClick={() => setMergeSeriesOpen(true)}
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
        description="Are you sure you want to delete this series? This action cannot be undone."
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
  onMergeSeriesClick: () => void;
  onDeleteSeriesClick: () => void;
}

const OptionsMenu = ({
  onMergeSeriesClick,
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
        <OptionMenuItem
          text="Merge with Series"
          icon={<AddLinkIcon />}
          onClick={() => {
            onMergeSeriesClick();
            handleClose();
          }}
        />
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
