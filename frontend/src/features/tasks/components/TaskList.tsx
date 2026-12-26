import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import {
  Box,
  Button,
  Chip,
  Divider,
  Paper,
  Stack,
  Typography,
} from "@mui/material";
import { type ReactElement, useState } from "react";

import type { TaskDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { TaskEntry } from "./TaskEntry";

const MAX_COLLAPSED_TASKS = 3;

interface TasksListProps {
  name: string;
  tasks: TaskDTO[];
  icon?: ReactElement;
}

const TasksList: React.FC<TasksListProps> = ({ name, icon, tasks }) => {
  const [expanded, setExpanded] = useState(false);

  const isCollapsible = tasks.length > MAX_COLLAPSED_TASKS;
  const visibleTasks =
    isCollapsible && !expanded ? tasks.slice(0, MAX_COLLAPSED_TASKS) : tasks;

  return (
    <Box component="section" sx={{ mt: 3 }}>
      <Stack
        direction="row"
        spacing={1}
        alignItems="center"
        sx={{ mb: 1, minHeight: 32 }}
      >
        {icon}
        <Typography variant="h6">{name}</Typography>
        <Chip label={tasks.length} size="small" />
      </Stack>

      <Paper variant="outlined">
        {tasks.length === 0 ? (
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{ px: 2, py: 1.5 }}
          >
            No {name.toLowerCase()}
          </Typography>
        ) : (
          <Stack divider={<Divider />}>
            {visibleTasks.map((task) => (
              <TaskEntry
                task={task}
                key={`${task.category}-${task.name}-${task.triggerName}-${task.lastExecution}`}
              />
            ))}
          </Stack>
        )}
      </Paper>

      {isCollapsible && (
        <Button
          fullWidth
          size="small"
          color="inherit"
          aria-expanded={expanded}
          endIcon={
            <ExpandMoreIcon
              sx={{
                transform: expanded ? "rotate(180deg)" : "rotate(0deg)",
                transition: "transform 200ms ease-in-out",
              }}
            />
          }
          onClick={() => setExpanded((prev) => !prev)}
          sx={{ mt: 1, color: "text.secondary", textTransform: "none" }}
        >
          {expanded
            ? "Show less"
            : `Show ${tasks.length - MAX_COLLAPSED_TASKS} more tasks`}
        </Button>
      )}
    </Box>
  );
};

export default TasksList;
