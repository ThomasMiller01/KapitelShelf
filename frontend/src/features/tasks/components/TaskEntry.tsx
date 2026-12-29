import {
  Box,
  Chip,
  LinearProgress,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import cronstrue from "cronstrue";
import type { ReactNode } from "react";

import {
  type FinishedReason as FinishedReasonDTO,
  type TaskDTO,
  TaskState,
} from "../../../lib/api/KapitelShelf.Api/api";
import { useLiveTimeUntil } from "../../../shared/hooks/useLiveTimeUntil";
import { FormatEmbeddedTimes, FormatTime } from "../../../shared/utils/TimeUtils";
import {
  GetTaskCategoryColor,
  GetTaskFinishedReasonColor,
  GetTaskFinishedReasonString,
} from "../utils/TaskUtils";
import { TaskFinishedReasonIcon } from "./TaskFinishedReasonIcon";
import { TaskTypeIcon } from "./TaskTypeIcon";

interface TaskEntryProps {
  task: TaskDTO;
}

export const TaskEntry: React.FC<TaskEntryProps> = ({ task }) => {
  const isRunning = task.state === TaskState.NUMBER_1;

  // a running task's message is more useful than its general description
  const text = FormatEmbeddedTimes(
    (isRunning && task.message) || task.description,
  );

  return (
    <Stack direction="row" spacing={2} sx={{ px: 2, py: 1.5 }}>
      <Box sx={{ pt: 0.25, color: "text.secondary" }}>
        <TaskTypeIcon task={task} />
      </Box>

      <Box sx={{ flexGrow: 1, minWidth: 0 }}>
        <Stack
          direction={{ xs: "column", sm: "row" }}
          columnGap={3}
          rowGap={0.5}
          alignItems={{ sm: "center" }}
        >
          <Box sx={{ flexGrow: 1, minWidth: 0 }}>
            <Stack
              direction="row"
              alignItems="center"
              flexWrap="wrap"
              columnGap={1}
              rowGap={0.5}
            >
              <Typography
                variant="subtitle1"
                lineHeight={1.4}
                sx={{ overflowWrap: "anywhere" }}
              >
                {task.name}
              </Typography>
              {task.category && (
                <Chip
                  label={task.category}
                  size="small"
                  sx={{
                    height: 20,
                    fontSize: "0.7rem",
                    ...GetTaskCategoryColor(task.category),
                  }}
                />
              )}
            </Stack>
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{ overflowWrap: "anywhere" }}
            >
              {text}
            </Typography>
          </Box>

          <TaskStatus task={task} />
        </Stack>

        {isRunning && (
          <LinearProgress
            aria-label={`Progress of ${task.name}`}
            variant={
              typeof task.progress === "number"
                ? "determinate"
                : "indeterminate"
            }
            value={task.progress ?? undefined}
            sx={{ mt: 1, height: 6, borderRadius: 3 }}
          />
        )}
      </Box>
    </Stack>
  );
};

// shows the one status that matters for the task state, the rest is in the tooltip
const TaskStatus: React.FC<TaskEntryProps> = ({ task }) => {
  const nextExecutionFormatted = useLiveTimeUntil({
    dateStr: task.nextExecution,
    allowPast: false,
  });
  const lastExecutionFormatted = useLiveTimeUntil({
    dateStr: task.lastExecution,
  });

  const lastExecution = FormatTime(task.lastExecution, "datetime");
  const schedule =
    task.isCronJob && task.cronExpression
      ? cronstrue.toString(task.cronExpression, {
          throwExceptionOnParseError: false,
        })
      : null;

  let status: ReactNode;
  let details: string[];
  switch (task.state) {
    case TaskState.NUMBER_1:
      status =
        typeof task.progress === "number" ? `${task.progress}%` : "Running";
      details = [`Started: ${lastExecution}`];
      break;

    case TaskState.NUMBER_2:
      status = (
        <Stack direction="row" spacing={1} alignItems="center">
          <FinishedReason reason={task.finishedReason} />
          <Typography variant="body2" color="text.secondary">
            {lastExecutionFormatted}
          </Typography>
        </Stack>
      );
      details = [`Finished: ${lastExecution}`];
      break;

    default:
      status = nextExecutionFormatted;
      details = [
        `Next run: ${FormatTime(task.nextExecution, "datetime")}`,
        `Last run: ${task.lastExecution ? lastExecution : "Never"}`,
      ];
      break;
  }

  if (schedule) {
    details.push(`Schedule: ${schedule}`);
  }

  return (
    <Tooltip
      title={details.map((detail) => (
        <div key={detail}>{detail}</div>
      ))}
    >
      <Typography
        variant="body2"
        component="div"
        noWrap
        tabIndex={0}
        sx={{ flexShrink: 0, width: "fit-content" }}
      >
        {status}
      </Typography>
    </Tooltip>
  );
};

interface FinishedReasonProps {
  reason: FinishedReasonDTO | undefined | null;
}

const FinishedReason: React.FC<FinishedReasonProps> = ({ reason }) => {
  if (reason === undefined || reason === null) {
    return "-";
  }

  return (
    <Stack direction="row" spacing={0.5} alignItems="center">
      <TaskFinishedReasonIcon reason={reason} fontSize="small" />
      <Typography
        variant="body2"
        color={`${GetTaskFinishedReasonColor(reason)}.main`}
      >
        {GetTaskFinishedReasonString(reason)}
      </Typography>
    </Stack>
  );
};
