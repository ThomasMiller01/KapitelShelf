import { Box, Button, Grid, Stack } from "@mui/material";
import { type ReactElement, useEffect, useState } from "react";

import { useMobile } from "../../../shared/hooks/useMobile";
import type { BookDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useBookSearchSuggestions } from "../../book/hooks/api/useBookSearchSuggestions";
import { NoItemsFoundCard } from "../../../shared/components/base/feedback/NoItemsFoundCard";
import { useLibraryView } from "../../library/hooks/useLibraryView";
import BookCard from "../../../shared/components/BookCard";

// 600ms after user stops typing
const SEARCHTERM_REST_MS = 600;

interface SearchSuggestionsProps {
  searchterm: string;
  onClick?: () => void;
  onSearchAll: () => void;
}

export const SearchSuggestions = ({
  searchterm,
  onClick,
  onSearchAll,
}: SearchSuggestionsProps): ReactElement => {
  const { isMobile } = useMobile();
  const { libraryUserId } = useLibraryView();

  const { mutateAsync: getSearchSuggestions, isSuccess } =
    useBookSearchSuggestions(libraryUserId);

  const [suggestions, setSuggestions] = useState<BookDTO[]>([]);
  useEffect(() => {
    const handle = setTimeout(
      () =>
        getSearchSuggestions(searchterm).then((response) =>
          setSuggestions(response)
        ),
      SEARCHTERM_REST_MS
    );
    return (): void => clearTimeout(handle);
  }, [searchterm, getSearchSuggestions]);

  if (searchterm !== "" && suggestions.length === 0 && isSuccess) {
    if (libraryUserId === undefined) {
      return <NoItemsFoundCard itemName="Books" small />;
    }

    return (
      <Stack alignItems="center" pb={2}>
        <NoItemsFoundCard
          itemName="Books found"
          extraSmall
          wording="normal"
        />
        <Button variant="outlined" size="small" onClick={onSearchAll}>
          Search all books
        </Button>
      </Stack>
    );
  }

  if (searchterm === "" || suggestions.length === 0) {
    return <></>;
  }

  return (
    <Box
      sx={{
        padding: "15px",
        paddingBottom: "10px",
      }}
    >
      <Grid container spacing={2}>
        {suggestions.map((suggestion) => (
          <Grid
            key={suggestion.id}
            size={{ xs: 6, sm: 12, md: 6, lg: 4, xl: 3 }}
          >
            <BookCard
              book={suggestion}
              showAuthor
              itemVariant={isMobile ? "normal" : "detailed"}
              onClick={onClick}
            />
          </Grid>
        ))}
      </Grid>
    </Box>
  );
};
