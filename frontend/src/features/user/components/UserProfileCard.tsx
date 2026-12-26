import AddIcon from "@mui/icons-material/Add";
import EditIcon from "@mui/icons-material/Edit";
import { Box, ButtonBase } from "@mui/material";
import type { ReactElement, ReactNode } from "react";
import { Link } from "react-router-dom";

import {
  ProfileImageTypeDTO,
  type UserDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import FancyText from "../../../shared/components/FancyText";
import { GetUserColor, ProfileImageTypeToSrc } from "../utils/UserProfileUtils";

interface ProfileTileProps {
  label: string;
  onClick: () => void;
  // shown inside of the square
  children: ReactNode;
  color?: string;
  // shown on the corner of the square
  action?: ReactNode;
}

const ProfileTile = ({
  label,
  onClick,
  children,
  color,
  action,
}: ProfileTileProps): ReactElement => (
  <Box sx={{ position: "relative", width: { xs: 136, sm: 168 } }}>
    <ButtonBase
      onClick={onClick}
      sx={{
        display: "block",
        width: "100%",
        borderRadius: "32px",
        "& .tile": { transition: "transform 0.2s, box-shadow 0.2s" },
        "&:hover .tile, &.Mui-focusVisible .tile": {
          transform: "translateY(-4px)",
          boxShadow: 8,
        },
        "&.Mui-focusVisible .tile": {
          outline: "3px solid",
          outlineColor: "text.primary",
          outlineOffset: "3px",
        },
      }}
    >
      <Box
        className="tile"
        sx={{
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          aspectRatio: "1 / 1",
          overflow: "hidden",
          borderRadius: "32px",
          color: "text.secondary",
          // no color for the tile to add a profile
          ...(color
            ? { bgcolor: color, boxShadow: 3 }
            : { border: "2px dashed", borderColor: "text.secondary" }),
        }}
      >
        {children}
      </Box>
      <FancyText variant="h6" noWrap title={label} sx={{ mt: 1, px: 0.5 }}>
        {label}
      </FancyText>
    </ButtonBase>
    {action}
  </Box>
);

interface UserProfileCardProps {
  userProfile: UserDTO;
  onClick: (userProfile: UserDTO) => void;
}

export const UserProfileCard = ({
  userProfile,
  onClick,
}: UserProfileCardProps): ReactElement => (
  <ProfileTile
    label={userProfile.username ?? ""}
    color={userProfile.color || GetUserColor(userProfile.username)}
    onClick={() => onClick(userProfile)}
    action={
      <Box
        sx={{
          position: "absolute",
          top: { xs: 136 - 34, sm: 168 - 34 },
          right: -6,
        }}
      >
        <IconButtonWithTooltip
          tooltip="Edit Profile"
          aria-label={`Edit ${userProfile.username}`}
          size="small"
          component={Link}
          to="/profile/edit"
          // the edit page always shows the selected profile
          onClick={() => onClick(userProfile)}
          sx={{
            bgcolor: "background.paper",
            border: "1px solid",
            borderColor: "divider",
            "&:hover": { bgcolor: "background.default" },
          }}
        >
          <EditIcon fontSize="small" />
        </IconButtonWithTooltip>
      </Box>
    }
  >
    <Box
      component="img"
      src={
        ProfileImageTypeToSrc[userProfile.image ?? ProfileImageTypeDTO.NUMBER_0]
      }
      // the name is shown below
      alt=""
      sx={{ width: "100%", height: "100%" }}
    />
  </ProfileTile>
);

interface AddProfileCardProps {
  onClick: () => void;
}

export const AddProfileCard = ({
  onClick,
}: AddProfileCardProps): ReactElement => (
  <ProfileTile label="Add Profile" onClick={onClick}>
    <AddIcon sx={{ fontSize: "4rem" }} />
  </ProfileTile>
);
