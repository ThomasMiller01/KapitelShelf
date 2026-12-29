import { FinishedReason } from "../../../lib/api/KapitelShelf.Api/api";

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
  reason: FinishedReason,
): "success" | "error" | "warning" | "info" => {
  switch (reason) {
    case FinishedReason.NUMBER_0:
      return "success";
    case FinishedReason.NUMBER_1:
      return "error";
    case FinishedReason.NUMBER_3:
      return "info";
    default:
      return "warning";
  }
};

export const GetTaskFinishedReasonString = (
  reason: FinishedReason,
): string => {
  switch (reason) {
    case FinishedReason.NUMBER_0:
      return "Completed";
    case FinishedReason.NUMBER_1:
      return "Error";
    case FinishedReason.NUMBER_2:
      return "Canceled";
    case FinishedReason.NUMBER_3:
      return "Deferred";
    case FinishedReason.NUMBER_4:
      return "Skipped";
    default:
      return "Unknown";
  }
};
