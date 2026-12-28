import AddIcon from "@mui/icons-material/Add";
import { Box, Button, Grid, Stack, Typography } from "@mui/material";
import { type ReactElement, useState } from "react";

import notfoundImage from "../../../assets/notfound.png";
import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import { useShelves } from "../hooks/api/useShelves";
import { IsShelfOwner } from "../utils/ShelfUtils";
import { ShelfDialog } from "./dialogs/ShelfDialog";
import { ShelfCard } from "./ShelfCard";

export const ShelvesList = (): ReactElement => {
  const { profile } = useUserProfile();
  const { data: shelves, isLoading, isError, refetch } = useShelves();
  const [createOpen, setCreateOpen] = useState(false);

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Shelves" />;
  }

  if (isError || shelves === undefined) {
    return <RequestErrorCard useImage itemName="shelves" onRetry={refetch} />;
  }

  const ownShelves = shelves.filter((x) => IsShelfOwner(x, profile?.id));
  const sharedShelves = shelves.filter((x) => !IsShelfOwner(x, profile?.id));

  const createButton = (
    <Button
      variant="contained"
      disableElevation
      startIcon={<AddIcon />}
      onClick={() => setCreateOpen(true)}
      sx={{ borderRadius: "20px", textTransform: "none", flexShrink: 0 }}
    >
      New shelf
    </Button>
  );

  return (
    <Box maxWidth={1500} mx="auto">
      {shelves.length === 0 ? (
        <Stack alignItems="center" textAlign="center" spacing={2} py={8} px={2}>
          <img src={notfoundImage} alt="" width={150} />
          <Typography variant="h5" fontWeight={600}>
            Create your first shelf
          </Typography>
          <Typography color="text.secondary" maxWidth={420}>
            Group series however you like, for example "Read next" or "Family
            favorites". Keep a shelf to yourself or share it with others.
          </Typography>
          {createButton}
        </Stack>
      ) : (
        <>
          <Stack
            direction="row"
            alignItems="center"
            justifyContent="space-between"
            mb={3}
          >
            <Typography variant="h4" component="h1" fontWeight={600}>
              Shelves
            </Typography>
            {createButton}
          </Stack>
          <ShelvesSection title="My shelves" shelves={ownShelves} />
          <ShelvesSection title="Shared with me" shelves={sharedShelves} />
        </>
      )}

      {createOpen && <ShelfDialog onClose={() => setCreateOpen(false)} />}
    </Box>
  );
};

interface ShelvesSectionProps {
  title: string;
  shelves: ShelfDTO[];
}

const ShelvesSection = ({
  title,
  shelves,
}: ShelvesSectionProps): ReactElement | null => {
  if (shelves.length === 0) {
    return null;
  }

  return (
    <Box component="section" mb={4}>
      <Typography
        component="h2"
        color="text.secondary"
        fontWeight={600}
        mb={1.5}
      >
        {title}
      </Typography>
      <Grid container spacing={2.5}>
        {shelves.map((shelf) => (
          <Grid key={shelf.id} size={{ xs: 12, sm: 6, lg: 4, xl: 3 }}>
            <ShelfCard shelf={shelf} />
          </Grid>
        ))}
      </Grid>
    </Box>
  );
};
