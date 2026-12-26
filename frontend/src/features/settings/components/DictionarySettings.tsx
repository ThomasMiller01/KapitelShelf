import { useMeaningLanguages } from "../../../shared/hooks/api/useDictionaryLanguages";
import { LanguagesRow } from "./LanguagesRow";
import { SettingsSection } from "./SettingsSection";

export const DictionarySettings: React.FC = () => {
  const { data: languages, isLoading } = useMeaningLanguages();

  const isAvailable = (languages?.length ?? 0) > 0;

  return (
    <SettingsSection
      title="Dictionary"
      description="Look up selected words in the reader."
      status={
        isLoading
          ? undefined
          : {
              label: isAvailable ? "Available" : "Not Available",
              active: isAvailable,
            }
      }
    >
      {languages && isAvailable && <LanguagesRow languages={languages} />}
    </SettingsSection>
  );
};
