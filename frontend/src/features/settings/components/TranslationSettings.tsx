import { useTranslationLanguages } from "../../../shared/hooks/api/useTranslationLanguages";
import { LanguagesRow } from "./LanguagesRow";
import { PreferredTargetSetting } from "./PreferredTargetSetting";
import { SettingsSection } from "./SettingsSection";

export const TranslationSettings: React.FC = () => {
  const { data: languages, isLoading } = useTranslationLanguages();

  const isAvailable = (languages?.length ?? 0) > 0;

  return (
    <SettingsSection
      title="Translations"
      description="Translate selected text in the reader."
      status={
        isLoading
          ? undefined
          : {
              label: isAvailable ? "Available" : "Not Available",
              active: isAvailable,
            }
      }
    >
      {languages && isAvailable && (
        <>
          <PreferredTargetSetting languages={languages} />
          <LanguagesRow languages={languages.map((x) => x.name)} />
        </>
      )}
    </SettingsSection>
  );
};
