import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  List,
  ListItem,
  ListItemText,
} from "@mui/material";
import type { ReactElement } from "react";

import type { BookDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { AuthorNames } from "../../authors/utils/AuthorUtils";

interface ExistingBookDialogProps {
  books: BookDTO[];
  onAdd: (book: BookDTO) => void;
  onCancel: () => void;
}

/**
 * Offers to add an existing book to the library, instead of creating it again.
 */
export const ExistingBookDialog = ({
  books,
  onAdd,
  onCancel,
}: ExistingBookDialogProps): ReactElement => (
  <Dialog open onClose={onCancel} fullWidth maxWidth="sm">
    <DialogTitle>This book already exists</DialogTitle>
    <DialogContent>
      <DialogContentText>
        You can add the series of the existing book to your library. The book is
        not changed, and your entries in the form are discarded.
      </DialogContentText>
      <List>
        {books.map((book) => (
          <ListItem key={book.id} disableGutters sx={{ gap: 2 }}>
            <ListItemText
              primary={book.title}
              secondary={AuthorNames(book.authors).join(", ")}
              sx={{ overflowWrap: "anywhere" }}
            />
            <Button
              variant="contained"
              onClick={() => onAdd(book)}
              sx={{ flexShrink: 0 }}
            >
              Add to my library
            </Button>
          </ListItem>
        ))}
      </List>
    </DialogContent>
    <DialogActions>
      <Button onClick={onCancel}>Back to the form</Button>
    </DialogActions>
  </Dialog>
);
