import MoreVertIcon from "@mui/icons-material/MoreVert";
import SyncIcon from "@mui/icons-material/Sync";
import {
  IconButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Stack,
  Typography,
} from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useSnackbar } from "notistack";
import { type ReactElement, useEffect, useState } from "react";

import {
  FinishedReasonNullable,
  TaskState,
} from "../../../lib/api/KapitelShelf.Api";
import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";
import PulsatingBadge from "../../../shared/components/base/feedback/PulsatingDot";
import { useApi } from "../../../shared/contexts/ApiProvider";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import { useSettingsList } from "../../settings/hooks/api/useSettingsList";
import { useTasksList } from "../../tasks/hooks/api/useTasksList";

export const WatchlistRefresh = (): ReactElement => {
  const { clients } = useApi();
  const queryClient = useQueryClient();
  const { enqueueSnackbar } = useSnackbar();

  const { data: settings } = useSettingsList();
  const { data: tasks } = useTasksList();

  const automaticEnabled = settings?.find(
    (setting) => setting.key === "watchlist.automatic-updates",
  )?.value;

  const watchlistTasks = tasks?.filter((task) => task.category === "Watchlist");

  const activeWatchlistTasks = watchlistTasks?.find(
    (task) => task.state === TaskState.NUMBER_1,
  );
  const manualRunning = activeWatchlistTasks?.triggerName === "Update now";
  const finished = watchlistTasks?.filter(
    (task) => task.state === TaskState.NUMBER_2 && task.lastExecution,
  );

  const latestRun = finished?.[0]?.lastExecution;
  const lastUpdated = finished?.find((task) => {
    const hasValidReason =
      task.finishedReason === FinishedReasonNullable.NUMBER_0 ||
      task.finishedReason === FinishedReasonNullable.NUMBER_4;

    const isWatchlistUpdate =
      task.name === "Update Watchlists" ||
      (automaticEnabled && task.name === "Automatic watchlist update");

    return hasValidReason && isWatchlistUpdate;
  })?.lastExecution;

  const {
    mutate: refreshWatchlistManually,
    isPending: refreshWatchlistPending,
  } = useMutation({
    mutationFn: () => clients.watchlist.watchlistRefreshPost(),
    onSuccess: () => {
      enqueueSnackbar(
        "Watchlist update queued. Large watchlists can take an hour or more. You can leave this page.",
        {
          variant: "info",
          autoHideDuration: 8000,
        },
      );
      return queryClient.invalidateQueries({ queryKey: ["tasks-list"] });
    },
    onError: () => {
      enqueueSnackbar("Could not start the refresh.", { variant: "error" });
    },
  });

  useEffect(() => {
    if (latestRun) {
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
    }
  }, [latestRun, queryClient]);

  return (
    <Stack direction="row" spacing={1.5} alignItems="center">
      {tasks && settings && (
        <Typography variant="caption" color="text.secondary">
          {lastUpdated
            ? `Last updated ${FormatTime(lastUpdated)}`
            : "No recent update"}
        </Typography>
      )}
      <PulsatingBadge
        variant="dot"
        color="success"
        invisible={!activeWatchlistTasks}
        title={activeWatchlistTasks ? "Updating watchlist" : undefined}
      >
        <OptionsMenu
          refreshWatchlistManually={refreshWatchlistManually}
          manualRunning={manualRunning}
          refreshWatchlistPending={refreshWatchlistPending}
        />
      </PulsatingBadge>
    </Stack>
  );
};

interface OptionsMenuProps {
  refreshWatchlistManually: () => void;
  manualRunning: boolean;
  refreshWatchlistPending: boolean;
}

const OptionsMenu = ({
  refreshWatchlistManually,
  manualRunning,
  refreshWatchlistPending,
}: OptionsMenuProps): ReactElement => {
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const updateDisabled = manualRunning || refreshWatchlistPending;
  const open = Boolean(anchorEl);
  const handleClick = (event: React.MouseEvent<HTMLButtonElement>): void => {
    setAnchorEl(event.currentTarget);
  };
  const handleClose = (): void => {
    setAnchorEl(null);
  };

  return (
    <>
      <IconButton onClick={handleClick}>
        <MoreVertIcon />
      </IconButton>
      <Menu anchorEl={anchorEl} open={open} onClose={handleClose}>
        <OptionMenuItem
          text="Update now"
          icon={<SyncIcon color="primary" />}
          disabled={updateDisabled}
          onClick={() => {
            handleClose();
            setConfirmOpen(true);
          }}
        />
      </Menu>
      <ConfirmDialog
        open={confirmOpen}
        title="Update watchlist now?"
        description="This checks all watched series across your installation except those checked in the last hour. Large watchlists can take an hour or more. You can leave this page while the update runs."
        confirmText="Update now"
        confirmColor="primary"
        onCancel={() => setConfirmOpen(false)}
        onConfirm={() => {
          setConfirmOpen(false);
          if (!updateDisabled) {
            refreshWatchlistManually();
          }
        }}
      />
    </>
  );
};

interface OptionMenuItemProps {
  text: string;
  icon?: ReactElement;
  disabled?: boolean;
  onClick: () => void;
}

const OptionMenuItem = ({
  text,
  icon,
  disabled = false,
  onClick,
}: OptionMenuItemProps): ReactElement => (
  <MenuItem onClick={onClick} disabled={disabled}>
    {icon && <ListItemIcon>{icon}</ListItemIcon>}
    <ListItemText>{text}</ListItemText>
  </MenuItem>
);
