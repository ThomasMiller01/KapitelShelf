import { Alert, Button, Stack, Typography } from "@mui/material";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type ReactElement, useEffect } from "react";

import {
  FinishedReasonNullable,
  TaskState,
} from "../../../lib/api/KapitelShelf.Api";
import PulsatingBadge from "../../../shared/components/base/feedback/PulsatingDot";
import { useApi } from "../../../shared/contexts/ApiProvider";
import { FormatTime } from "../../../shared/utils/TimeUtils";
import { useSettingsList } from "../../settings/hooks/api/useSettingsList";
import { useTasksList } from "../../tasks/hooks/api/useTasksList";

export const WatchlistRefresh = (): ReactElement => {
  const { clients } = useApi();
  const queryClient = useQueryClient();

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
    isError: refreshWatchlistError,
  } = useMutation({
    mutationFn: () => clients.watchlist.watchlistRefreshPost(),
    onSuccess: () =>
      queryClient.invalidateQueries({ queryKey: ["tasks-list"] }),
  });

  useEffect(() => {
    if (latestRun) {
      void queryClient.invalidateQueries({ queryKey: ["watchlist"] });
    }
  }, [latestRun, queryClient]);

  return (
    <Stack direction="row" spacing={1.5} alignItems="end" sx={{ my: 2 }}>
      <PulsatingBadge
        variant="dot"
        color="success"
        invisible={!activeWatchlistTasks}
        title={activeWatchlistTasks ? "Updating watchlist" : undefined}
      >
        <Button
          title="Check series that haven’t been checked in the last hour"
          variant="contained"
          onClick={() => refreshWatchlistManually()}
          disabled={manualRunning || refreshWatchlistPending}
          size="small"
        >
          Update now
        </Button>
      </PulsatingBadge>
      {tasks && settings && (
        <Typography variant="caption" color="text.secondary">
          {lastUpdated
            ? `Last updated ${FormatTime(lastUpdated)}`
            : "No recent update"}
        </Typography>
      )}
      {refreshWatchlistError && (
        <Alert severity="error">Could not start the refresh.</Alert>
      )}
    </Stack>
  );
};
