import {
  alpha,
  styled,
  Switch,
} from "@mui/material";
import { pink } from "@mui/material/colors";
import React, { useState } from "react";

import ConfirmDialog from "../../../../shared/components/base/feedback/ConfirmDialog";
import type { TypeSettingProps } from "./SettingItem";

const PinkSwitch = styled(Switch)(({ theme }) => ({
  "& .MuiSwitch-switchBase.Mui-checked": {
    color: pink[600],
    "&:hover": {
      backgroundColor: alpha(pink[600], theme.palette.action.hoverOpacity),
    },
  },
  "& .MuiSwitch-switchBase.Mui-checked + .MuiSwitch-track": {
    backgroundColor: pink[600],
  },
}));

export interface EnableConfirmation {
  title: string;
  description: string;
  confirmText: string;
}

interface BooleanSettingProps extends TypeSettingProps {
  // ask before turning the setting on, turning it off never asks
  confirmEnable?: EnableConfirmation;
}

export const BooleanSetting: React.FC<BooleanSettingProps> = ({
  setting: { value },
  label,
  update,
  enabled,
  confirmEnable,
}) => {
  const [confirmOpen, setConfirmOpen] = useState(false);

  const handleChange = (checked: boolean): void => {
    if (checked && confirmEnable) {
      setConfirmOpen(true);
      return;
    }

    update(checked);
  };

  return (
    <>
      <PinkSwitch
        checked={value === true}
        onChange={(e) => handleChange(e.target.checked)}
        disabled={!enabled}
        slotProps={{ input: { "aria-label": label } }}
      />
      {confirmEnable && (
        <ConfirmDialog
          {...confirmEnable}
          open={confirmOpen}
          onCancel={() => setConfirmOpen(false)}
          onConfirm={() => {
            setConfirmOpen(false);
            update(true);
          }}
        />
      )}
    </>
  );
};
