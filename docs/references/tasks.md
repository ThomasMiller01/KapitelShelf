# Tasks

KapitelShelf uses tasks for background work, such as long-running imports or recurring maintenance jobs. Tasks may start automatically or be triggered by user actions (for example, configuring a new cloud storage).

## Access the Tasks View

- Open the profile context menu to access the tasks page quickly. The menu also displays the number of running tasks.

  ![Tasks Context Menu](../.attachments/references/tasks/tasks_context_menu.png)

- Alternatively, open the settings sidebar and select **Tasks** (the entry appears after you click the settings option).

  ![Tasks Sidebar Entry](../.attachments/references/tasks/tasks_sidebar_entry.png)

## Common Task Attributes

Each task exposes a shared set of details:

| Attribute      | Description                                                                           |
| -------------- | ------------------------------------------------------------------------------------- |
| Type (icon)    | Indicates whether the task is a cronjob, recurring task, or single execution.        |
| Name           | Human-readable name of the task.                                                      |
| Description    | Additional context about what the task does.                                         |
| Category       | Colour-coded category for quick recognition.                                         |
| Last run       | When the task last started. Shown as **Started** for running tasks and **Finished** for finished tasks. |

Some tasks include extra information depending on their state or type. Hover over a task's status on the right to see its exact run times and schedule.

## Task Types and Additional Attributes

### Scheduled Task

| Attribute | Description                      |
| --------- | -------------------------------- |
| Next run  | Scheduled time for the next run. |

### Running Task

| Attribute | Description                                                                                |
| --------- | ------------------------------------------------------------------------------------------ |
| Progress  | Completion percentage.                                                                     |
| Message   | Task-defined message such as download speed or estimated time remaining. Replaces the description while the task runs.                   |

### Finished Task

| Attribute       | Description                                                   |
| --------------- | ------------------------------------------------------------- |
| Result          | Shows whether the task completed, failed, was canceled, was deferred or was skipped. |

**Finished Tasks** keeps the 100 most recent one-shot runs in memory, newest first. Entries expire during the first cleanup after seven days. Restarting KapitelShelf clears this history. Recurring jobs return to **Scheduled Tasks** between runs.

### Type Cronjob

| Attribute | Description                                   |
| --------- | --------------------------------------------- |
| Schedule  | Cron expression or schedule describing when the job runs. |

## Tasks View

![Tasks view](../.attachments/references/tasks/tasks_view.png)
