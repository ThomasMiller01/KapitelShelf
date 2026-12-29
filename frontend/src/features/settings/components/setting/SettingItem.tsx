/* eslint-disable @typescript-eslint/no-explicit-any */
import type { ReactNode } from "react";
import React from "react";

import type { ObjectSettingsDTO } from "../../../../lib/api/KapitelShelf.Api/index.ts";
import { useUpdateSetting } from "../../hooks/api/useUpdateSetting";
import type { EnableConfirmation } from "./BooleanSetting";
import { BooleanSetting } from "./BooleanSetting";
import { EnumSetting } from "./EnumSetting";
import { ListStringAsBoolean } from "./ListStringAsBoolean";
import { SettingRow } from "./SettingRow";
import { StringSetting } from "./StringSetting";

interface BaseSettingItemProps {
  setting: ObjectSettingsDTO | undefined;
  label: string;
  description?: string;
  details?: ReactNode;
  enabled?: boolean;
}

type SettingItemProps = BaseSettingItemProps &
  (
    | { type: "boolean"; confirmEnable?: EnableConfirmation }
    | { type: "string"; placeholder?: string; secret?: boolean }
    | { type: "enum"; options?: Array<{ value: string; label: ReactNode }> }
    | {
        type: "list{string}-as-boolean";
        options?: Array<{ value: string; label: string; description?: string }>;
      }
  );

export const SettingItem: React.FC<SettingItemProps> = (props) => {
  const { setting, label, description, details, enabled = true } = props;
  const { mutate: updateSetting } = useUpdateSetting(setting);

  if (setting === undefined) {
    return <></>;
  }

  const control: TypeSettingProps = {
    setting,
    label,
    enabled,
    update: (value) => updateSetting(value),
  };

  // has a row for each option
  if (props.type === "list{string}-as-boolean") {
    return (
      <ListStringAsBoolean {...control} options={props.options} />
    );
  }

  return (
    <SettingRow
      label={label}
      description={description}
      details={details}
      enabled={enabled}
      wideControl={props.type !== "boolean"}
    >
      {props.type === "boolean" && (
        <BooleanSetting {...control} confirmEnable={props.confirmEnable} />
      )}
      {props.type === "enum" && (
        <EnumSetting {...control} options={props.options} />
      )}
      {props.type === "string" && (
        <StringSetting
          {...control}
          placeholder={props.placeholder}
          secret={props.secret}
        />
      )}
    </SettingRow>
  );
};

export interface TypeSettingProps {
  setting: ObjectSettingsDTO;
  label: string;
  enabled: boolean;
  update: (value: any) => void;
}
