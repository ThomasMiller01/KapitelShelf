import AddToPhotosIcon from "@mui/icons-material/AddToPhotos";
import OpenInNewIcon from "@mui/icons-material/OpenInNew";
import {
  Avatar,
  Dialog,
  Link,
  List,
  ListItem,
  ListItemAvatar,
  ListItemButton,
  ListItemText,
} from "@mui/material";
import React, { useState } from "react";
import { useNavigate } from "react-router-dom";

import bookCover from "../../../assets/books/nocover.png";
import type { BookDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";
import ItemCardLayout, {
  MetadataItem,
} from "../../../shared/components/layout/ItemCard/ItemCardLayout";
import { useMobile } from "../../../shared/hooks/useMobile";
import { useNotification } from "../../../shared/hooks/useNotification";
import { FormatTimeUntil } from "../../../shared/utils/TimeUtils";
import { LocationUrl } from "../../location/utils/LocationUtils";
import { useAddResultToLibrary } from "../hooks/api/useAddResultToLibrary";

interface ResultCardProps {
  book: BookDTO;
  stacked?: boolean;
}

export const ResultCard: React.FC<ResultCardProps> = ({
  book,
  stacked = false,
}) => {
  const { isMobile } = useMobile();
  const navigate = useNavigate();
  const { triggerNavigate } = useNotification();

  const { mutateAsync: mutateAddBookToLibrary } = useAddResultToLibrary();

  const [menuOpen, setMenuOpen] = useState(false);

  const onClickAddToLibrary = async (): Promise<void> => {
    setMenuOpen(false);

    const result = await mutateAddBookToLibrary(book);
    if (result === undefined) {
      return;
    }

    if (result.alreadyExisted) {
      triggerNavigate({
        operation: "Already existed, added to your library",
        itemName: result.book.title ?? "",
      });
    }

    navigate(`/library/books/${result.book.id}`);
  };

  const timeUntilRelease = FormatTimeUntil(book.releaseDate, false, "calender");
  const isReleased = timeUntilRelease === "-";

  return (
    <>
      <ItemCardLayout
        itemVariant="normal"
        small
        raised
        stacked={stacked}
        title={book.title}
        link={!isReleased ? LocationUrl(book.location!) : undefined}
        externalLink
        onClick={isReleased ? (): void => setMenuOpen(true) : undefined}
        description={book.description}
        image={book.cover?.filePath}
        fallbackImage={bookCover}
        badge={
          book.seriesNumber !== 0 ? book.seriesNumber?.toString() : undefined
        }
        metadata={[
          <MetadataItem
            sx={{
              fontSize: MetadataFontSize(isMobile),
              height: MetadataFontSize(isMobile),
            }}
            key="pages"
          >
            {book.pageNumber &&
              book.pageNumber !== 0 &&
              `${book.pageNumber} pages`}
          </MetadataItem>,
          <MetadataItem
            sx={{
              fontSize: "0.75rem",
              color: isReleased ? "success.light" : "info.light",
            }}
            key="release-date"
          >
            {isReleased ? "Book is Released!" : `Release ${timeUntilRelease}`}
          </MetadataItem>,
        ]}
      />
      <Dialog onClose={() => setMenuOpen(false)} open={menuOpen} maxWidth="xs">
        <List sx={{ margin: "0 auto" }}>
          <ListItem
            disablePadding
            component={Link}
            href={LocationUrl(book.location!)}
            target="_blank"
            rel="noreferrer"
          >
            <ListItemButton onClick={() => setMenuOpen(false)}>
              <ListItemAvatar>
                <Avatar>
                  <OpenInNewIcon color="primary" />
                </Avatar>
              </ListItemAvatar>
              <ListItemText primary="Open in Browser" />
            </ListItemButton>
          </ListItem>
          <ListItem disablePadding>
            <ListItemButton onClick={onClickAddToLibrary}>
              <ListItemAvatar>
                <Avatar>
                  <AddToPhotosIcon color="primary" />
                </Avatar>
              </ListItemAvatar>
              <ListItemText primary="Add to Library" />
            </ListItemButton>
          </ListItem>
        </List>
      </Dialog>
    </>
  );
};

const MetadataFontSize = (isMobile: boolean): string => {
  if (isMobile) {
    // mobile
    return "0.6rem !important";
  }

  // desktop
  return "0.7rem !important";
};
