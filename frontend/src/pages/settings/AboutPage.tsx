import BugReportIcon from "@mui/icons-material/BugReport";
import CloudQueueIcon from "@mui/icons-material/CloudQueue";
import DevicesIcon from "@mui/icons-material/Devices";
import ForumIcon from "@mui/icons-material/Forum";
import MenuBookIcon from "@mui/icons-material/MenuBook";
import NewReleasesIcon from "@mui/icons-material/NewReleases";
import OpenInNewIcon from "@mui/icons-material/OpenInNew";
import {
  Box,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Typography,
} from "@mui/material";
import type { ReactElement } from "react";

import { SettingsSection } from "../../features/settings/components/SettingsSection";
import { useVersion } from "../../shared/hooks/api/useVersion";

const REPOSITORY_URL = "https://github.com/ThomasMiller01/KapitelShelf";

const Links = [
  {
    name: "Documentation",
    icon: <MenuBookIcon />,
    url: `${REPOSITORY_URL}/blob/main/docs/README.md`,
  },
  {
    name: "Releases",
    icon: <NewReleasesIcon />,
    url: `${REPOSITORY_URL}/releases`,
  },
  {
    name: "Report a problem",
    icon: <BugReportIcon />,
    url: `${REPOSITORY_URL}/issues/new/choose`,
  },
  {
    name: "Ask a question",
    icon: <ForumIcon />,
    url: `${REPOSITORY_URL}/discussions`,
  },
];

export const AboutPage = (): ReactElement => {
  const { APP_VERSION, BACKEND_VERSION } = useVersion();

  return (
    <Box padding="20px" maxWidth="md">
      <Typography variant="h5">About</Typography>
      <SettingsSection
        title="Version"
        description="Include the version when you report a problem."
      >
        <List disablePadding>
          <ListItem>
            <ListItemIcon>
              <DevicesIcon />
            </ListItemIcon>
            <ListItemText primary={`Frontend v${APP_VERSION}`} />
          </ListItem>
          <ListItem>
            <ListItemIcon>
              <CloudQueueIcon />
            </ListItemIcon>
            <ListItemText primary={`Backend v${BACKEND_VERSION}`} />
          </ListItem>
        </List>
      </SettingsSection>
      <SettingsSection title="Help and Links">
        <List disablePadding>
          {Links.map(({ name, icon, url }) => (
            <ListItemButton
              key={url}
              component="a"
              href={url}
              target="_blank"
              rel="noopener noreferrer"
            >
              <ListItemIcon>{icon}</ListItemIcon>
              <ListItemText primary={name} />
              <OpenInNewIcon fontSize="small" color="action" />
            </ListItemButton>
          ))}
        </List>
      </SettingsSection>
    </Box>
  );
};
