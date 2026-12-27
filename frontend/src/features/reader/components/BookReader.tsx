import { Box } from "@mui/material";
import { styled } from "@mui/material/styles";
import { useQueryClient } from "@tanstack/react-query";
import { useSnackbar } from "notistack";
import {
  type ReactElement,
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";
import { useNavigate } from "react-router-dom";

import {
  AuthorNames,
  ShortenAuthorNames,
} from "../../authors/utils/AuthorUtils";
import type { BookDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useApi } from "../../../shared/contexts/ApiProvider";
import { useUserProfile } from "../../../shared/hooks/useUserProfile";
import type { BookLocation, ReadingDocument } from "../utils/Document";
import { openBook } from "../utils/OpenBook/ReadBook";
import { ReadingView } from "./ReadingView";
import { ReaderThemeProvider } from "./ThemeProvider";

const FeedbackWrapper = styled(Box)(({ theme }) => ({
  minHeight: "90vh",
  width: "100vw",
  display: "flex",
  padding: "20px",
  flexDirection: "column",
  alignItems: "center",
  justifyContent: "center",
  backgroundColor: (theme.vars ?? theme).palette.background.default,
}));

type LoadedBook =
  | { document: ReadingDocument; startAt: BookLocation }
  | { error: string };

const BookReader = ({
  book,
}: {
  book: BookDTO & { id: string };
}): ReactElement => {
  const { clients } = useApi();
  const { profile } = useUserProfile();
  const { enqueueSnackbar } = useSnackbar();
  const navigate = useNavigate();

  const queryClient = useQueryClient();
  const [loaded, setLoaded] = useState<LoadedBook>();
  const [attempt, setAttempt] = useState(0);
  const writes = useRef(Promise.resolve());

  const userId = profile?.id;
  const bookId = book.id;
  const returnUrl = "/library/books/" + bookId;
  const fileName =
    book.location?.fileInfo?.fileName ??
    book.location?.fileInfo?.filePath ??
    "";
  const extension = fileName.slice(fileName.lastIndexOf(".") + 1).toLowerCase();

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    let opened: ReadingDocument | undefined;
    setLoaded(undefined);

    const load = async (): Promise<void> => {
      try {
        const [file, progress] = await Promise.all([
          clients.books.booksBookIdFileGet(bookId, {
            responseType: "blob",
            signal,
          }),
          userId
            ? clients.books.booksBookIdReadingPut(bookId, userId, undefined, {
                signal,
                // The generated client serializes an omitted body as an empty location.
                transformRequest: (): string => "null",
              })
            : undefined,
        ]);

        if (signal.aborted) {
          return;
        }

        const document = await openBook(
          file.data as unknown as Blob,
          extension,
        );

        if (signal.aborted) {
          document.dispose?.();
          return;
        }

        opened = document;
        const savedSection = progress?.data.currentSection ?? 0;
        const contentOffset = progress?.data.contentOffset;
        const section =
          (contentOffset === undefined || contentOffset === null) &&
          savedSection > 0
            ? await document.resolveLegacySection?.(savedSection)
            : savedSection;

        if (signal.aborted) {
          return;
        }

        setLoaded({
          document,
          startAt:
            section !== undefined &&
            section >= 0 &&
            section < document.sections.length
              ? { section, offset: contentOffset ?? 0 }
              : { section: 0, offset: 0 },
        });

        void queryClient.invalidateQueries({
          queryKey: ["last-read-books", userId],
        });
      } catch (error) {
        if (!signal.aborted) {
          setLoaded({
            error:
              error instanceof Error
                ? error.message
                : "The book could not be opened.",
          });
        }
      }
    };

    void load();
    return (): void => {
      controller.abort();
      opened?.dispose?.();
    };
  }, [attempt, bookId, clients.books, extension, queryClient, userId]);

  const save = useCallback(
    ({ section, offset }: BookLocation): void => {
      if (!userId) {
        return;
      }

      writes.current = writes.current
        .then(async () => {
          await clients.books.booksBookIdReadingPut(bookId, userId, {
            currentSection: section,
            contentOffset: offset,
          });
        })
        .catch(() => {
          enqueueSnackbar("Couldn't save your reading position.", {
            variant: "error",
            preventDuplicate: true,
          });
        });
    },
    [bookId, clients.books, enqueueSnackbar, userId],
  );

  if (!loaded) {
    return (
      <FeedbackWrapper>
        <LoadingCard useImage itemName="Book" />
      </FeedbackWrapper>
    );
  }

  if ("error" in loaded) {
    return (
      <FeedbackWrapper>
        <RequestErrorCard
          itemName="book"
          useImage
          subtitle={loaded.error}
          onRetry={() => setAttempt((value) => value + 1)}
          secondAction={() => navigate(returnUrl)}
          secondActionText="Back to book"
        />
      </FeedbackWrapper>
    );
  }

  return (
    <ReaderThemeProvider>
      <ReadingView
        title={book.title ?? "Book"}
        subtitle={ShortenAuthorNames(AuthorNames(book.authors))}
        returnUrl={returnUrl}
        book={loaded.document}
        bookPageCount={book.pageNumber ?? undefined}
        startAt={loaded.startAt}
        onSave={save}
      />
    </ReaderThemeProvider>
  );
};

export default BookReader;
