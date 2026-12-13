import { type ReactElement } from "react";
import { useParams } from "react-router-dom";

import { useBookById } from "../../features/book";
import BookReader, { useReaderStatusBar } from "../../features/reader";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";

const ReadBookPage = (): ReactElement => {
  const { bookId } = useParams<{
    bookId: string;
  }>();
  const { data: book, isLoading, isError, refetch } = useBookById(bookId);

  useReaderStatusBar();

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Book" showRandomFacts />;
  }

  if (isError || !book?.id) {
    return <RequestErrorCard useImage itemName="book" onRetry={refetch} />;
  }

  return <BookReader book={{ ...book, id: book.id }} />;
};

export default ReadBookPage;
