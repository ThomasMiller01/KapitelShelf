import type { ReactElement } from "react";

import type { ReaderTranslationLanguage } from "../../../shared/hooks/api/useTranslationLanguages";
import { useSetting } from "../../../shared/hooks/useSetting";
import { EnumSetting } from "./setting/EnumSetting";
import { SettingRow } from "./setting/SettingRow";

const PREFERRED_TARGET_KEY = "translation.preferred.target";
const PREFERRED_TARGET_DEFAULT = "en";

interface PreferredTargetSettingProps {
  languages: ReaderTranslationLanguage[];
}

export const PreferredTargetSetting = ({
  languages,
}: PreferredTargetSettingProps): ReactElement => {
  // [user setting] preferred target language
  const [preferredTarget, setPreferredTarget] = useSetting<string>(
    PREFERRED_TARGET_KEY,
    PREFERRED_TARGET_DEFAULT,
  );

  return (
    <SettingRow
      label="Preferred Target"
      description="Select the language the reader translates selected text into."
      wideControl
    >
      <EnumSetting
        setting={{ key: PREFERRED_TARGET_KEY, value: preferredTarget }}
        label="Preferred Target"
        update={setPreferredTarget}
        options={[...languages]
          .sort((a, b) => a.name.localeCompare(b.name))
          .map(({ name, code }) => ({ label: name, value: code }))}
        enabled
      />
    </SettingRow>
  );
};
