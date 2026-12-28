import InfoOutlinedIcon from "@mui/icons-material/InfoOutlined";
import OpenInNewIcon from "@mui/icons-material/OpenInNew";
import {
  Button,
  Step,
  StepContent,
  StepLabel,
  Stepper,
  Typography,
} from "@mui/material";
import type { ReactElement, ReactNode } from "react";

import type { ObjectSettingsDTO } from "../../../lib/api/KapitelShelf.Api";
import { SettingGroup } from "./setting/SettingGroup";
import { SettingItem } from "./setting/SettingItem";
import { SettingsSection } from "./SettingsSection";

interface GuideStep {
  title: string;
  description: ReactNode;
  link?: { label: string; href: string };
}

const API_KEY_STEPS: GuideStep[] = [
  {
    title: "Create a project",
    description: (
      <>
        Sign in with your Google account and create a project, e.g.{" "}
        <b>KapitelShelf</b>.
      </>
    ),
    link: {
      label: "Google Cloud Console",
      href: "https://console.cloud.google.com/projectcreate",
    },
  },
  {
    title: "Enable the Books API",
    description: (
      <>
        Check that your project is selected and click <b>Enable</b>.
      </>
    ),
    link: {
      label: "Books API",
      href: "https://console.cloud.google.com/apis/library/books.googleapis.com",
    },
  },
  {
    title: "Create the key",
    description: (
      <>
        Click <b>Create credentials</b> and select <b>API key</b>. Under{" "}
        <b>API restrictions</b>, restrict it to the <b>Books API</b>. Do not
        restrict it to websites, because the KapitelShelf server uses the key.
      </>
    ),
    link: {
      label: "Credentials",
      href: "https://console.cloud.google.com/apis/credentials",
    },
  },
  {
    title: "Add it to KapitelShelf",
    description:
      "Paste the key into the field above. It is saved automatically.",
  },
];

export const MetadataSettings = ({
  settings,
}: {
  settings: ObjectSettingsDTO[];
}): ReactElement => {
  const apiKey = settings.find(
    (setting) => setting.key === "metadata.googlebooks.api-key",
  );

  return (
    <SettingsSection title="Metadata">
      <SettingItem
        setting={apiKey}
        type="string"
        secret
        label="Google Books API Key"
        placeholder="Paste your API key"
        description="Google is only available as a metadata source when a key is set."
      />
      {apiKey && (
        <SettingGroup
          title="How to get your Google Books API key"
          icon={<InfoOutlinedIcon fontSize="small" />}
          collapsible
        >
          <ApiKeyGuide />
        </SettingGroup>
      )}
    </SettingsSection>
  );
};

// the steps are only numbered, all of them are always visible
const ApiKeyGuide = (): ReactElement => (
  <Stepper orientation="vertical" nonLinear sx={{ px: 2, py: 1 }}>
    {API_KEY_STEPS.map(({ title, description, link }) => (
      <Step key={title} active>
        <StepLabel>{title}</StepLabel>
        <StepContent>
          <Typography variant="body2" color="text.secondary">
            {description}
          </Typography>
          {link && (
            <Button
              href={link.href}
              target="_blank"
              rel="noreferrer"
              size="small"
              variant="outlined"
              endIcon={<OpenInNewIcon />}
              sx={{ mt: 1, textTransform: "none", py: 0.2 }}
            >
              {link.label}
            </Button>
          )}
        </StepContent>
      </Step>
    ))}
  </Stepper>
);
