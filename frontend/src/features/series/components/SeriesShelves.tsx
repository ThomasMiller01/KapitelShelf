import ShelvesIcon from "@mui/icons-material/Shelves";
import { Chip, Stack } from "@mui/material";
import type { ReactElement } from "react";
import { Link } from "react-router-dom";

import { useShelves } from "../../shelves/hooks/api/useShelves";

interface SeriesShelvesProps {
  seriesId: string;
}

/**
 * The own and shared shelves a series is on.
 */
export const SeriesShelves = ({
  seriesId,
}: SeriesShelvesProps): ReactElement | null => {
  const { data: shelves } = useShelves(seriesId);

  if (!shelves?.length) {
    return null;
  }

  return (
    <Stack direction="row" flexWrap="wrap" gap={1} px="24px" pt={2}>
      {shelves.map((shelf) => (
        <Chip
          key={shelf.id}
          icon={<ShelvesIcon />}
          label={shelf.name}
          component={Link}
          to={`/library/shelves/${shelf.id}`}
          size="small"
          clickable
        />
      ))}
    </Stack>
  );
};
