import { Slider, Stack } from "@mui/material";
import { useRef, useState } from "react";

import type { PageDestination, PageProgress } from "../utils/BookPageProgress";

export interface TimelineProps {
  pageProgress: PageProgress;
  savedPage: number;
  onPreview: (destination: PageDestination) => void;
  onNavigate: (destination: PageDestination) => void;
  onSaved: () => void;
}

export const Timeline: React.FC<TimelineProps> = ({
  pageProgress,
  savedPage,
  onPreview,
  onNavigate,
  onSaved,
}) => {
  const scale = useRef<{ progress: PageProgress; savedPage: number }>(null);
  const [preview, setPreview] = useState<number>();
  const progress = scale.current?.progress ?? pageProgress;
  const marker = scale.current?.savedPage ?? savedPage;
  const { absoluteCurrentPage, absoluteTotalPages } = progress;

  return (
    <Stack px={2.5} pt={{ xs: 0, md: 1 }} pb={1} borderRadius={1}>
      <Slider
        aria-label="Reading position"
        marks={[{ label: "Saved · " + marker, value: marker }]}
        size="small"
        max={Math.max(2, absoluteTotalPages)}
        min={1}
        disabled={absoluteTotalPages === 1}
        value={preview ?? absoluteCurrentPage}
        valueLabelDisplay="auto"
        sx={{
          "& .MuiSlider-mark": {
            width: 4,
            height: 4,
            borderRadius: "50%",
            border: "1.5px solid",
            borderColor: "primary.main",
            backgroundColor: "primary.main",
            opacity: 1,
          },
          "& .MuiSlider-markLabel": {
            fontSize: "0.7rem",
            color: "text.secondary",
            whiteSpace: "nowrap",
            transform:
              "translateX(-" +
              ((marker - 1) / Math.max(absoluteTotalPages - 1, 1)) * 100 +
              "%)",
          },
        }}
        onKeyDown={(event) => event.stopPropagation()}
        onChange={(_, page) => {
          if (typeof page !== "number") {
            return;
          }
          scale.current ??= { progress: pageProgress, savedPage };
          setPreview(page);
          onPreview(scale.current.progress.getLocation(page));
        }}
        onChangeCommitted={({ type }, page) => {
          if (typeof page !== "number") {
            return;
          }
          const committed = scale.current ?? {
            progress: pageProgress,
            savedPage,
          };
          scale.current = null;
          setPreview(undefined);
          if (
            !type.startsWith("key") &&
            Math.abs(page - committed.savedPage) <=
              Math.floor((committed.progress.absoluteTotalPages - 1) * 0.01)
          ) {
            onSaved();
          } else {
            onNavigate(committed.progress.getLocation(page));
          }
        }}
      />
    </Stack>
  );
};
