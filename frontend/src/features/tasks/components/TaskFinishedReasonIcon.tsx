import CancelOutlinedIcon from "@mui/icons-material/CancelOutlined";
import CheckCircleOutlineIcon from "@mui/icons-material/CheckCircleOutline";
import ErrorOutlineIcon from "@mui/icons-material/ErrorOutline";
import HourglassEmptyIcon from "@mui/icons-material/HourglassEmpty";
import SkipNextOutlinedIcon from "@mui/icons-material/SkipNextOutlined";
import type { SvgIconOwnProps } from "@mui/material";

import { FinishedReasonNullable } from "../../../lib/api/KapitelShelf.Api/api";

interface TaskFinishedReasonIconProps extends SvgIconOwnProps {
  reason: FinishedReasonNullable | undefined;
}

export const TaskFinishedReasonIcon: React.FC<TaskFinishedReasonIconProps> = ({
  reason,
  ...props
}) => {
  switch (reason) {
    case FinishedReasonNullable.NUMBER_0:
      return <CheckCircleOutlineIcon {...props} color="success" />;
    case FinishedReasonNullable.NUMBER_1:
      return <ErrorOutlineIcon {...props} color="error" />;
    case FinishedReasonNullable.NUMBER_2:
      return <CancelOutlinedIcon {...props} color="warning" />;
    case FinishedReasonNullable.NUMBER_3:
      return <HourglassEmptyIcon {...props} color="info" />;
    case FinishedReasonNullable.NUMBER_4:
      return <SkipNextOutlinedIcon {...props} color="warning" />;
    default:
      return <></>;
  }
};
