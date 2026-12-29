import CancelOutlinedIcon from "@mui/icons-material/CancelOutlined";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import ErrorOutlineIcon from "@mui/icons-material/ErrorOutline";
import HourglassEmptyIcon from "@mui/icons-material/HourglassEmpty";
import SkipNextOutlinedIcon from "@mui/icons-material/SkipNextOutlined";
import type { SvgIconOwnProps } from "@mui/material";

import { FinishedReason } from "../../../lib/api/KapitelShelf.Api/api";

interface TaskFinishedReasonIconProps extends SvgIconOwnProps {
  reason: FinishedReason | undefined;
}

export const TaskFinishedReasonIcon: React.FC<TaskFinishedReasonIconProps> = ({
  reason,
  ...props
}) => {
  switch (reason) {
    case FinishedReason.NUMBER_0:
      return <CheckCircleOutlineIcon {...props} color="success" />;
    case FinishedReason.NUMBER_1:
      return <ErrorOutlineIcon {...props} color="error" />;
    case FinishedReason.NUMBER_2:
      return <CancelOutlinedIcon {...props} color="warning" />;
    case FinishedReason.NUMBER_3:
      return <HourglassEmptyIcon {...props} color="info" />;
    case FinishedReason.NUMBER_4:
      return <SkipNextOutlinedIcon {...props} color="warning" />;
    default:
      return <></>;
  }
};
