import { Box, Stack, Typography } from "@mui/material";
import { type ReactElement, useState } from "react";

import { TaskList, TaskStateIcon, useTasksList } from "../../features/tasks";
import type { TaskDTO } from "../../lib/api/KapitelShelf.Api/api";
import { TaskState } from "../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";
import { HiddenFilter } from "../../shared/components/base/HiddenFilter";

const nextExecutionTime = (task: TaskDTO): number =>
  task.nextExecution ? Date.parse(task.nextExecution) : Infinity;

export const TasksPage = (): ReactElement => {
  const { data: tasks, isLoading, isError, refetch } = useTasksList();

  const [filteredTasks, setFilteredTasks] = useState<TaskDTO[]>(tasks ?? []);

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Tasks" showRandomFacts />;
  }

  if (isError) {
    return <RequestErrorCard useImage itemName="Tasks" onRetry={refetch} />;
  }

  return (
    <Box padding="20px">
      <Stack direction="row" alignItems="center" justifyContent="space-between">
        <Typography variant="h5">Tasks</Typography>
        <HiddenFilter
          items={tasks ?? []}
          settingsKey="tasks.hide.categories"
          defaultHiddenOptions={["Maintenance"]}
          tooltip="Hide tasks by category"
          extractValue={(x) => x.category}
          onFilteredChange={(next) => setFilteredTasks(next)}
        />
      </Stack>
      <TaskList
        name="Active Tasks"
        icon={
          <TaskStateIcon
            state={TaskState.NUMBER_1}
            animated={
              (
                filteredTasks?.filter((x) => x.state === TaskState.NUMBER_1) ??
                []
              ).length > 0
            }
          />
        }
        tasks={
          filteredTasks?.filter((x) => x.state === TaskState.NUMBER_1) ?? []
        }
      />
      <TaskList
        name="Scheduled Tasks"
        icon={<TaskStateIcon state={TaskState.NUMBER_0} />}
        tasks={
          filteredTasks
            .filter((task) => task.state === TaskState.NUMBER_0)
            .sort((a, b) => nextExecutionTime(a) - nextExecutionTime(b))
        }
      />
      <TaskList
        name="Finished Tasks"
        icon={<TaskStateIcon state={TaskState.NUMBER_2} />}
        tasks={
          filteredTasks?.filter((x) => x.state === TaskState.NUMBER_2) ?? []
        }
      />
    </Box>
  );
};
