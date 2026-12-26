import { Avatar, Box, Paper, Stack, Typography } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

import type { ProfileImageTypeDTO } from "../../../lib/api/KapitelShelf.Api/api";
import {
  ProfileImageTypeToName,
  ProfileImageTypeToSrc,
} from "../utils/UserProfileUtils";

interface ProfileCardProps {
  image: ProfileImageTypeDTO;
  color: string;
  // shown next to the avatar
  children: ReactNode;
  // shown on the corner of the avatar
  avatarAction?: ReactNode;
  // shown below the avatar, over the full width
  footer?: ReactNode;
}

export const ProfileCard = ({
  image,
  color,
  children,
  avatarAction,
  footer,
}: ProfileCardProps): ReactElement => (
  <Paper
    variant="outlined"
    sx={{ overflow: "hidden", pb: footer ? undefined : 1.5 }}
  >
    <Box sx={{ height: { xs: 75, md: 96 }, bgcolor: color }} />
    <Stack direction="row" gap={2} sx={{ px: 2, pb: 2 }}>
      {/* overlaps the banner */}
      <Box
        sx={{
          flexShrink: 0,
          width: { xs: 96, sm: 120 },
          mt: { xs: "-40px", sm: "-56px" },
        }}
      >
        <Box sx={{ position: "relative" }}>
          <Avatar
            variant="rounded"
            src={ProfileImageTypeToSrc[image]}
            // the name is shown below
            alt=""
            sx={{
              width: "100%",
              height: { xs: 96, sm: 120 },
              borderRadius: "24px",
              border: "4px solid",
              borderColor: "background.paper",
              bgcolor: color,
            }}
          />
          {avatarAction && (
            <Box sx={{ position: "absolute", bottom: 2, right: -6 }}>
              {avatarAction}
            </Box>
          )}
        </Box>
        <Typography
          variant="body2"
          color="text.secondary"
          sx={{ mt: 0.5, textAlign: "center" }}
        >
          {ProfileImageTypeToName[image]}
        </Typography>
      </Box>
      <Box sx={{ minWidth: 0, flexGrow: 1, pt: 1 }}>{children}</Box>
    </Stack>
    {footer}
  </Paper>
);
