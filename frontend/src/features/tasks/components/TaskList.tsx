import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import {
  Button,
  Divider,
  IconButton,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { TaskDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { NoItemsFoundCard } from "../../../shared/components/base/feedback/NoItemsFoundCard";
import { TaskEntry } from "./TaskEntry";

const MAX_COLLAPSED_TASKS = 3;

interface TasksListItemsProps {
  name: string;
  tasks: TaskDTO[];
}

interface TasksListProps extends TasksListItemsProps {
  icon?: ReactElement;
}

const TasksList: React.FC<TasksListProps> = ({ name, icon, tasks }) => {
  const [expanded, setExpanded] = useState(false);

  const isCollapsible = tasks.length > MAX_COLLAPSED_TASKS;
  const isCollapsed = isCollapsible && !expanded;

  const visibleTasks = isCollapsed
    ? tasks.slice(0, MAX_COLLAPSED_TASKS)
    : tasks;

  return (
    <Paper sx={{ my: 2, py: 1.2, px: 2 }}>
      <Stack
        direction="row"
        spacing={1}
        alignItems="center"
        mb="5px"
        onClick={() => isCollapsible && setExpanded((prev) => !prev)}
        sx={{ cursor: isCollapsible ? "pointer" : "default" }}
      >
        {icon}
        <Typography variant="h6">
          {name}
          {isCollapsed && (
            <Typography component="span" color="text.secondary" sx={{ ml: 1 }}>
              ({visibleTasks.length} / {tasks.length})
            </Typography>
          )}
        </Typography>

        {isCollapsible && (
          <IconButton
            size="small"
            aria-label={expanded ? "Collapse tasks" : "Expand tasks"}
            aria-expanded={expanded}
            sx={{ ml: "auto !important" }}
          >
            <ExpandMoreIcon
              sx={{
                transform: expanded ? "rotate(180deg)" : "rotate(0deg)",
                transition: "transform 200ms ease-in-out",
              }}
            />
          </IconButton>
        )}
      </Stack>

      <Divider sx={{ mb: 2 }} />

      <TasksListItems name={name} tasks={visibleTasks} />

      {isCollapsed && (
        <Button
          fullWidth
          size="small"
          color="inherit"
          endIcon={<ExpandMoreIcon />}
          onClick={() => setExpanded(true)}
          sx={{
            mt: 1.5,
            color: "text.secondary",
            textTransform: "none",
          }}
        >
          Show {tasks.length - visibleTasks.length} more tasks
        </Button>
      )}
    </Paper>
  );
};

const TasksListItems: React.FC<TasksListItemsProps> = ({ name, tasks }) => {
  if (tasks.length === 0) {
    return <NoItemsFoundCard itemName={name} extraSmall wording="normal" />;
  }

  return (
    <Stack spacing={{ xs: 1.5, lg: 1 }}>
      {tasks.map((task) => (
        <TaskEntry
          task={task}
          key={`${task.category}-${task.name}-${task.lastExecution}`}
        />
      ))}
    </Stack>
  );
};

export default TasksList;
