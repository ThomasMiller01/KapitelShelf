import ShelvesIcon from "@mui/icons-material/Shelves";
import { Box } from "@mui/material";
import type { ReactElement } from "react";

import bookCover from "../../../assets/books/nocover.png";
import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { CoverUrl } from "../../../shared/utils/FileUtils";

interface ShelfProps {
  shelf: ShelfDTO;
}

/**
 * The blurred first cover, fills its parent.
 */
export const ShelfBackdrop = ({ shelf }: ShelfProps): ReactElement => {
  const coverUrl = CoverUrl(shelf.coverBooks?.[0]);

  return (
    <Box
      aria-hidden
      sx={{
        position: "absolute",
        inset: 0,
        background: (theme) =>
          `linear-gradient(135deg, ${theme.palette.secondary.main}55, ${theme.palette.primary.main}22)`,
        "&::before": coverUrl && {
          content: '""',
          position: "absolute",
          inset: "-40px",
          backgroundImage: `url("${coverUrl}")`,
          backgroundSize: "cover",
          backgroundPosition: "center",
          filter: "blur(28px) saturate(1.3)",
          opacity: 0.55,
        },
      }}
    />
  );
};

interface ShelfCoversProps extends ShelfProps {
  height: number;
  maxCovers?: number;
}

/**
 * The first covers, overlapping each other.
 */
export const ShelfCovers = ({
  shelf,
  height,
  maxCovers,
}: ShelfCoversProps): ReactElement => {
  const covers = (shelf.coverBooks ?? []).slice(0, maxCovers);

  if (covers.length === 0) {
    return (
      <ShelvesIcon
        sx={{ fontSize: height * 0.45, color: "text.secondary", opacity: 0.6 }}
      />
    );
  }

  return (
    <Box display="flex" justifyContent="center">
      {covers.map((book, index) => (
        <Box
          key={book.id}
          className="shelf-cover"
          component="img"
          src={CoverUrl(book)}
          onError={(event) => {
            event.currentTarget.onerror = null;
            event.currentTarget.src = bookCover;
          }}
          alt={book.title ?? ""}
          sx={{
            height,
            aspectRatio: "2 / 3",
            objectFit: "cover",
            borderRadius: height < 60 ? "3px" : "6px",
            boxShadow: "0 6px 16px rgba(0, 0, 0, 0.35)",
            position: "relative",
            // the first cover is on top
            zIndex: covers.length - index,
            ml: index === 0 ? 0 : `-${height * 0.24}px`,
            transition: "margin 0.25s ease",
          }}
        />
      ))}
    </Box>
  );
};
