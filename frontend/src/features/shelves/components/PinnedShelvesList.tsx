import { Box, Card, Typography } from "@mui/material";
import type { ReactElement } from "react";

import { ScrollableList } from "../../../shared/components/base/ScrollableList";
import { ActionWrapper } from "../../../shared/components/layout/ItemCard/ItemCardLayout";
import { usePinnedShelves } from "../hooks/usePinnedShelves";
import { ShelfCovers } from "./ShelfCovers";

export const PinnedShelvesList = (): ReactElement | null => {
  const { pinnedShelves } = usePinnedShelves();

  if (pinnedShelves.length === 0) {
    return null;
  }

  return (
    <ScrollableList title="Pinned Shelves" itemWidth={230} itemGap={16}>
      {pinnedShelves.map((shelf) => (
        <Card key={shelf.id} sx={{ borderRadius: "14px" }}>
          <ActionWrapper
            link={`/library/shelves/${shelf.id}`}
            sx={{
              display: "flex",
              alignItems: "center",
              justifyContent: "flex-start",
              gap: 1.5,
              p: 1.2,
              height: 76,
            }}
          >
            <Box aria-hidden flexShrink={0}>
              <ShelfCovers shelf={shelf} height={54} maxCovers={3} />
            </Box>
            <Box minWidth={0}>
              <Typography noWrap fontWeight={600} title={shelf.name ?? ""}>
                {shelf.name}
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {shelf.totalSeries} series
              </Typography>
            </Box>
          </ActionWrapper>
        </Card>
      ))}
    </ScrollableList>
  );
};
