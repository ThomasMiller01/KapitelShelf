import CloseIcon from "@mui/icons-material/Close";
import EditIcon from "@mui/icons-material/Edit";
import { Box, Button, Chip, styled } from "@mui/material";
import { type ReactElement } from "react";
import { useParams } from "react-router-dom";

import { useLibraryView } from "../../features/library";
import {
  EditableSeriesDetails,
  useSeriesById,
  useUpdateSeries,
} from "../../features/series";
import type { SeriesDTO } from "../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";
import ItemAppBar from "../../shared/components/base/ItemAppBar";
import { useGoBack } from "../../shared/hooks/useGoBack";
import { useMobile } from "../../shared/hooks/useMobile";

const EditingBadge = styled(Chip, {
  shouldForwardProp: (prop) => prop !== "isMobile",
})<{ isMobile: boolean }>(({ isMobile }) => ({
  fontSize: isMobile ? "0.82rem" : "0.95rem",
}));

const EditSeriesDetailPage = (): ReactElement => {
  const { seriesId } = useParams<{
    seriesId: string;
  }>();
  const { isMobile } = useMobile();
  const { withView } = useLibraryView();
  const seriesUrl = withView(`/library/series/${seriesId}`);
  const goBack = useGoBack(seriesUrl);

  const { data: series, isLoading, isError, refetch } = useSeriesById(seriesId);
  const { mutateAsync: updateSeries } = useUpdateSeries();

  if (isLoading) {
    return (
      <LoadingCard useImage delayed itemName="Series to edit" showRandomFacts />
    );
  }

  if (isError || series === undefined || series === null) {
    return (
      <RequestErrorCard useImage itemName="series to edit" onRetry={refetch} />
    );
  }

  const onUpdate = async (series: SeriesDTO): Promise<void> => {
    await updateSeries({ id: seriesId, ...series });

    goBack();
  };

  return (
    <Box>
      <ItemAppBar
        title={`${series.name}`}
        fallbackUrl={seriesUrl}
        addons={[
          <EditingBadge
            key="editing"
            label="EDIT ~ SERIES"
            isMobile={isMobile}
          />,
        ]}
        actions={[
          <Button
            onClick={goBack}
            key="cancel"
            startIcon={<CloseIcon />}
            variant="contained"
            size="small"
          >
            Cancel
          </Button>,
        ]}
      />
      <EditableSeriesDetails
        initial={series}
        action={{
          name: "Edit Series",
          onClick: onUpdate,
          icon: <EditIcon />,
        }}
      />
    </Box>
  );
};

export default EditSeriesDetailPage;
