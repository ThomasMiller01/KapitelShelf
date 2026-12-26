import React, { useMemo } from "react";

import { BooleanSetting } from "./BooleanSetting";
import { SettingGroup } from "./SettingGroup";
import type { TypeSettingProps } from "./SettingItem";
import { SettingRow } from "./SettingRow";

interface ListStringAsBooleanProps extends TypeSettingProps {
  options?: Array<{ value: string; label: string; description?: string }>;
}

export const ListStringAsBoolean: React.FC<ListStringAsBooleanProps> = ({
  setting,
  label,
  update,
  options,
  enabled,
}) => {
  const enabledSet = useMemo<Set<string>>(
    () => new Set(setting.value),
    [setting.value],
  );

  const handleToggle = (optionValue: string, isEnabled: boolean): void => {
    const next = new Set(enabledSet);

    if (isEnabled) {
      next.add(optionValue);
    } else {
      next.delete(optionValue);
    }

    update(Array.from(next).sort());
  };

  return (
    <SettingGroup title={label}>
      {options?.map((option) => (
        <SettingRow
          key={option.value}
          label={option.label}
          description={option.description}
          enabled={enabled}
        >
          <BooleanSetting
            setting={{ value: enabledSet.has(option.value) }}
            label={option.label}
            update={(x) => handleToggle(option.value, x === true)}
            enabled={enabled}
          />
        </SettingRow>
      ))}
    </SettingGroup>
  );
};
