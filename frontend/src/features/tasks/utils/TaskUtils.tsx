import { FinishedReasonNullable } from "../../../lib/api/KapitelShelf.Api/api";

export const TaskCategoryColors: Record<string, string> = {
  Maintenance: "#A13B00",
  ["Cloud Storage"]: "#005662",
  Watchlist: "#53286e",
  Ai: "#007A7A",
};

// unknown categories keep the default chip colors of the current theme
export const GetTaskCategoryColor = (
  category: string,
): { bgcolor: string; color: string } | undefined =>
  category in TaskCategoryColors
    ? { bgcolor: TaskCategoryColors[category], color: "#fff" }
    : undefined;

export const GetTaskFinishedReasonColor = (
  reason: FinishedReasonNullable,
): "success" | "error" | "warning" | "info" => {
  switch (reason) {
    case FinishedReasonNullable.NUMBER_0:
      return "success";
    case FinishedReasonNullable.NUMBER_1:
      return "error";
    case FinishedReasonNullable.NUMBER_3:
      return "info";
    default:
      return "warning";
  }
};

export const GetTaskFinishedReasonString = (
  reason: FinishedReasonNullable,
): string => {
  switch (reason) {
    case FinishedReasonNullable.NUMBER_0:
      return "Completed";
    case FinishedReasonNullable.NUMBER_1:
      return "Error";
    case FinishedReasonNullable.NUMBER_2:
      return "Canceled";
    case FinishedReasonNullable.NUMBER_3:
      return "Deferred";
    case FinishedReasonNullable.NUMBER_4:
      return "Skipped";
    default:
      return "Unknown";
  }
};
