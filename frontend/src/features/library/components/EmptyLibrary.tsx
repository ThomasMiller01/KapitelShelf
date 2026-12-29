import { Button, Stack, Typography } from "@mui/material";
import type { ReactElement } from "react";
import { Link } from "react-router-dom";

import notfoundImage from "../../../assets/notfound.png";
import { ALL_BOOKS, MY_LIBRARY, useLibraryView } from "../hooks/useLibraryView";

/**
 * Explains how to add books to the own library, or that the library of another profile is empty.
 */
export const EmptyLibrary = (): ReactElement => {
  const { view, setView } = useLibraryView();
  const isMine = view === MY_LIBRARY;

  return (
    <Stack alignItems="center" textAlign="center" spacing={3} px={3} py={8}>
      <img src={notfoundImage} alt="" width={150} />
      <Typography variant="h5" component="h2">
        {isMine ? "Your library is empty" : "This library is empty"}
      </Typography>
      {isMine && (
        <Typography color="text.secondary" maxWidth={520}>
          The series of books you create or import appear here. To add an
          existing series, open it under &ldquo;All books&rdquo; and add it to
          your library.
        </Typography>
      )}
      <Stack
        direction="row"
        flexWrap="wrap"
        justifyContent="center"
        useFlexGap
        spacing={1.5}
      >
        {isMine && (
          <>
            <Button
              component={Link}
              to="/library/books/import"
              variant="contained"
            >
              Import book
            </Button>
            <Button
              component={Link}
              to="/library/books/create"
              variant="outlined"
            >
              Create book
            </Button>
          </>
        )}
        <Button variant="outlined" onClick={() => setView(ALL_BOOKS)}>
          All books
        </Button>
      </Stack>
    </Stack>
  );
};
