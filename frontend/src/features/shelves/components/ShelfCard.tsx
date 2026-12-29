import { Box, Card, Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";

import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { ActionWrapper } from "../../../shared/components/layout/ItemCard/ItemCardLayout";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { IsShelfOwner, IsShelfShared } from "../utils/ShelfUtils";
import { PinShelfButton } from "./PinShelfButton";
import { ShelfBackdrop, ShelfCovers } from "./ShelfCovers";
import { ShelfPeople } from "./ShelfProfileAvatar";

interface ShelfCardProps {
  shelf: ShelfDTO;
}

export const ShelfCard = ({ shelf }: ShelfCardProps): ReactElement => {
  const { profile } = useUserProfile();
  const isShared = IsShelfShared(shelf);

  const sharedText = IsShelfOwner(shelf, profile?.id)
    ? "Shared"
    : `Shared by ${shelf.owner?.username}`;

  return (
    <Card
      elevation={0}
      sx={{
        position: "relative",
        height: "100%",
        borderRadius: "16px",
        border: "1px solid",
        borderColor: "divider",
        transition: "transform 0.2s ease, box-shadow 0.2s ease",
        "&:hover, &:focus-within": { boxShadow: 8 },
        "@media (hover: hover)": {
          "&:hover": { transform: "translateY(-4px)" },
          // spread the covers a bit
          "&:hover .shelf-cover + .shelf-cover": { ml: "-22px" },
        },
      }}
    >
      <ActionWrapper
        link={`/library/shelves/${shelf.id}`}
        sx={{ height: "100%" }}
      >
        <Box
          sx={{
            position: "relative",
            overflow: "hidden",
            height: 172,
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
          }}
        >
          <ShelfBackdrop shelf={shelf} />
          <Box position="relative">
            <ShelfCovers shelf={shelf} height={124} />
          </Box>
        </Box>
        <Stack
          direction="row"
          alignItems="center"
          justifyContent="space-between"
          spacing={1}
          px={2}
          py={1.5}
        >
          <Box minWidth={0}>
            <Typography
              noWrap
              title={shelf.name ?? ""}
              fontSize="1.05rem"
              fontWeight={600}
            >
              {shelf.name}
            </Typography>
            <Typography variant="body2" color="text.secondary" noWrap>
              {shelf.totalSeries} series{isShared && ` • ${sharedText}`}
            </Typography>
          </Box>
          {isShared && <ShelfPeople shelf={shelf} />}
        </Stack>
      </ActionWrapper>
      {/* not inside the link of the card */}
      <Box sx={{ position: "absolute", top: 8, right: 8 }}>
        <PinShelfButton
          shelf={shelf}
          sx={{
            bgcolor: "background.paper",
            "&:hover": { bgcolor: "background.default" },
          }}
        />
      </Box>
    </Card>
  );
};
