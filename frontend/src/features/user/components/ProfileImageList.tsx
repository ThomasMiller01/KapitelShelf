import CheckCircleIcon from "@mui/icons-material/CheckCircle";
import { Box, ButtonBase, Divider, Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";

import type { ProfileImageTypeDTO } from "../../../lib/api/KapitelShelf.Api/api";
import {
  ProfileImageCategories,
  ProfileImageTypeToName,
  ProfileImageTypeToSrc,
} from "../utils/UserProfileUtils";

interface ProfileImageListProps {
  value: ProfileImageTypeDTO;
  onClick: (profileImageType: ProfileImageTypeDTO) => void;
  profileColor: string;
}

export const ProfileImageList = ({
  value,
  onClick,
  profileColor,
}: ProfileImageListProps): ReactElement => (
  <Stack spacing={3}>
    {Object.entries(ProfileImageCategories).map(([category, images]) => (
      <Box key={category}>
        <Typography
          variant="overline"
          component="div"
          color="text.secondary"
          fontSize="1rem"
          lineHeight="1"
        >
          {category}
        </Typography>
        <Divider
          sx={{
            mt: 1,
            mb: 2,
            borderStyle: "dashed",
            borderColor: "text.secondary",
            filter: "brightness(75%)",
          }}
        />
        <Box
          sx={{
            display: "grid",
            alignItems: "start",
            gridTemplateColumns: {
              xs: "repeat(2, 1fr)",
              sm: "repeat(5, 1fr)",
            },
            gap: { xs: 1.5, sm: 2 },
          }}
        >
          {images.map((image) => (
            <ProfileImageTile
              key={image}
              image={image}
              color={profileColor}
              selected={image === value}
              onClick={() => onClick(image)}
            />
          ))}
        </Box>
      </Box>
    ))}
  </Stack>
);

interface ProfileImageTileProps {
  image: ProfileImageTypeDTO;
  color: string;
  selected: boolean;
  onClick: () => void;
}

const ProfileImageTile = ({
  image,
  color,
  selected,
  onClick,
}: ProfileImageTileProps): ReactElement => (
  <ButtonBase
    onClick={onClick}
    aria-pressed={selected}
    sx={{
      display: "block",
      minWidth: 0,
      borderRadius: "20px",
      "&:hover img, &.Mui-focusVisible img": { transform: "scale(1.06)" },
      "&.Mui-focusVisible": {
        outline: "2px solid",
        outlineColor: "text.primary",
        outlineOffset: "2px",
      },
    }}
  >
    <Box
      sx={{
        position: "relative",
        aspectRatio: "1 / 1",
        overflow: "hidden",
        borderRadius: "20px",
        border: "3px solid",
        borderColor: selected ? "text.primary" : "transparent",
        // no color below the transparent border
        backgroundClip: "padding-box",
        bgcolor: color,
      }}
    >
      <Box
        component="img"
        src={ProfileImageTypeToSrc[image]}
        // the name is shown below
        alt=""
        sx={{
          display: "block",
          width: "100%",
          height: "100%",
          transition: "transform 0.2s",
        }}
      />
      {selected && (
        <CheckCircleIcon
          sx={{
            position: "absolute",
            top: 6,
            right: 6,
            borderRadius: "50%",
            color: "text.primary",
            bgcolor: "background.paper",
          }}
        />
      )}
    </Box>
    <Typography
      variant="body2"
      component="div"
      color={selected ? "text.primary" : "text.secondary"}
      sx={{ mt: 0.5, textAlign: "center" }}
    >
      {ProfileImageTypeToName[image]}
    </Typography>
  </ButtonBase>
);
