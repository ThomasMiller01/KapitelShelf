import DeleteIcon from "@mui/icons-material/Delete";
import EditIcon from "@mui/icons-material/Edit";
import LibraryAddIcon from "@mui/icons-material/LibraryAdd";
import { Box, IconButton } from "@mui/material";
import { type ReactElement, useState } from "react";
import { Link, useParams } from "react-router-dom";

import { BookDetails, useBookById, useDeleteBook } from "../../features/book";
import { useLibraryView, useUpdateLibrarySeries } from "../../features/library";
import ConfirmDialog from "../../shared/components/base/feedback/ConfirmDialog";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";
import { IconButtonWithTooltip } from "../../shared/components/base/IconButtonWithTooltip";
import ItemAppBar from "../../shared/components/base/ItemAppBar";
import { useGoBack } from "../../shared/hooks/useGoBack";
import { useUserProfile } from "../../shared/hooks/useUserProfile";

const BookDetailPage = (): ReactElement => {
  const { bookId } = useParams<{
    bookId: string;
  }>();
  const { profile } = useUserProfile();
  const { withView } = useLibraryView();

  const { data: book, isLoading, isError, refetch } = useBookById(bookId);

  const { mutate: updateLibrary, isPending: isUpdatingLibrary } =
    useUpdateLibrarySeries();

  const seriesUrl = withView(`/library/series/${book?.series?.id}`);
  const goBack = useGoBack(seriesUrl);

  const { mutateAsync: deleteBook } = useDeleteBook(bookId);

  const [deleteOpen, setDeleteOpen] = useState(false);
  const onDelete = async (): Promise<void> => {
    setDeleteOpen(false);

    await deleteBook();

    goBack();
  };

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Book" showRandomFacts />;
  }

  if (isError || book === undefined || book === null) {
    return <RequestErrorCard useImage itemName="book" onRetry={refetch} />;
  }

  const inLibrary = book.libraries?.some((x) => x.id === profile?.id) ?? false;
  const otherLibraries = book.libraries
    ?.filter((x) => x.id !== profile?.id)
    .map((x) => x.username)
    .join(", ");

  return (
    <Box>
      <ItemAppBar
        title={book?.title}
        fallbackUrl={seriesUrl}
        actions={[
          // it can only be removed on the page of the series, as this affects all its books
          !inLibrary && (
            <IconButtonWithTooltip
              key="library"
              tooltip="Add series to my library"
              aria-label="Add series to my library"
              disabled={isUpdatingLibrary}
              onClick={() =>
                updateLibrary({
                  seriesIds: [book.series?.id ?? ""],
                  inLibrary: true,
                })
              }
            >
              <LibraryAddIcon />
            </IconButtonWithTooltip>
          ),
          <IconButton
            component={Link}
            to={withView(`/library/books/${book.id}/edit`)}
            key="edit"
          >
            <EditIcon />
          </IconButton>,
          <IconButton onClick={() => setDeleteOpen(true)} key="delete">
            <DeleteIcon />
          </IconButton>,
        ]}
      />
      <BookDetails book={book} />
      <ConfirmDialog
        open={deleteOpen}
        onCancel={() => setDeleteOpen(false)}
        onConfirm={onDelete}
        title="Confirm to delete this book"
        description={`Are you sure you want to delete this book? It is deleted for everyone.${
          otherLibraries
            ? ` It is also in the library of: ${otherLibraries}.`
            : ""
        } This action cannot be undone.`}
      />
    </Box>
  );
};

export default BookDetailPage;
