import NoteAddIcon from "@mui/icons-material/NoteAdd";
import { Box } from "@mui/material";
import { type ReactElement, useState } from "react";
import { useNavigate } from "react-router-dom";

import {
  EditableBookDetails,
  ExistingBookDialog,
  useCreateBook,
  useUploadCover,
  useUploadFile,
} from "../../features/book";
import { useUpdateLibrarySeries } from "../../features/library";
import FancyText from "../../shared/components/FancyText";
import type { BookDTO } from "../../lib/api/KapitelShelf.Api/api";

const CreateBookPage = (): ReactElement => {
  const navigate = useNavigate();

  const { mutateAsync: createBook } = useCreateBook();
  const { mutateAsync: uploadCover } = useUploadCover();
  const { mutateAsync: uploadFile } = useUploadFile();
  const { mutateAsync: updateLibrary } = useUpdateLibrarySeries();

  const [existingBooks, setExistingBooks] = useState<BookDTO[]>([]);
  const onAddExisting = async (book: BookDTO): Promise<void> => {
    await updateLibrary({
      seriesIds: [book.series?.id ?? ""],
      inLibrary: true,
    });
    navigate(`/library/books/${book.id}`, { replace: true });
  };

  const onCreate = async (
    book: BookDTO,
    cover: File,
    bookFile?: File
  ): Promise<void> => {
    const { createdBook, existingBooks } = await createBook(book);
    if (existingBooks) {
      setExistingBooks(existingBooks);
      return;
    }

    if (
      createdBook?.id === undefined ||
      createdBook.title === undefined ||
      createdBook.title === null
    ) {
      // only continue, if creation was successful
      return;
    }

    // dont upload the nocover image
    if (cover.name !== "nocover.png") {
      await uploadCover({ bookId: createdBook.id, coverFile: cover });
    }

    if (bookFile !== undefined) {
      await uploadFile({ bookId: createdBook.id, bookFile });
    }

    // going back should not show the filled out form again
    navigate(`/library/books/${createdBook.id}`, { replace: true });
  };

  return (
    <Box padding="24px">
      <FancyText variant="h4" textAlign="center" gutterBottom>
        Create a new Book
      </FancyText>
      <EditableBookDetails
        action={{
          name: "Create Book",
          icon: <NoteAddIcon />,
          onClick: onCreate,
        }}
      />
      {existingBooks.length > 0 && (
        <ExistingBookDialog
          books={existingBooks}
          onAdd={onAddExisting}
          onCancel={() => setExistingBooks([])}
        />
      )}
    </Box>
  );
};

export default CreateBookPage;
