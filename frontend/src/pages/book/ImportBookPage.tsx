import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import { Box, Divider } from "@mui/material";
import { useQueryClient } from "@tanstack/react-query";
import { type ReactElement, useCallback } from "react";
import { NavLink } from "react-router-dom";

import { useImportBook } from "../../features/book";
import { ButtonWithTooltip } from "../../shared/components/base/ButtonWithTooltip";
import FileUploadDropzone from "../../shared/components/base/FileUploadDropzone";
import FancyText from "../../shared/components/FancyText";
import { useMobile } from "../../shared/hooks/useMobile";
import { useNotification } from "../../shared/hooks/useNotification";
import type { ImportResultDTO } from "../../lib/api/KapitelShelf.Api/api";
import {
  BookFilePickerTypes,
  BookFileTypeNames,
  BookFileTypes,
} from "../../shared/utils/FileTypesUtils";

const ImportBookPage = (): ReactElement => {
  const { isMobile } = useMobile();
  const { triggerNavigate, triggerError } = useNotification();
  const queryClient = useQueryClient();

  const { mutateAsync: importBook } = useImportBook();

  const onSingleImportResult = useCallback(
    async (importResult: ImportResultDTO): Promise<void> => {
      // only a single book was imported

      // check if the import was sucessful
      if (importResult.errors && importResult.errors.length > 0) {
        triggerError({
          operation: "Importing Book",
          errorMessage: importResult.errors[0],
        });
        return;
      }

      if (importResult.importedBooks && importResult.importedBooks.length > 0) {
        triggerNavigate({
          operation: importResult.importedBooks[0].alreadyExisted
            ? "Already existed, added to your library"
            : "Imported the following book",
          itemName: importResult.importedBooks[0].title ?? "",
          url: `/library/books/${importResult.importedBooks[0].id}`,
        });
      }
    },
    [triggerError, triggerNavigate]
  );

  const onBulkImportResult = useCallback(
    async (importResult: ImportResultDTO): Promise<void> => {
      // multiple books were imported

      // check for errors in the import result
      if (importResult.errors && importResult.errors.length > 0) {
        triggerError({
          operation: "Importing Books",
          errorMessage: `${importResult.errors.length} Error(s) occurred`,
        });
        setTimeout(() => {
          void queryClient.invalidateQueries({ queryKey: ["notifications-stats"] });
        }, 500);
      }

      // if there were any books imported, offer navigation to the library
      const importedBooks = importResult.importedBooks ?? [];
      const existingCount = importedBooks.filter(
        (book) => book.alreadyExisted,
      ).length;
      const newCount = importedBooks.length - existingCount;
      if (newCount > 0) {
        triggerNavigate({
          operation: "Importing successful",
          itemName: `${newCount} Book(s)`,
          url: `/library`,
        });
      }

      // the notification lists their titles
      if (existingCount > 0) {
        triggerNavigate({
          operation: "Already existed, added to your library",
          itemName: `${existingCount} Book(s)`,
          url: "/notifications",
        });
        setTimeout(() => {
          void queryClient.invalidateQueries({ queryKey: ["notifications-stats"] });
        }, 500);
      }
    },
    [triggerError, triggerNavigate]
  );

  const importFile = useCallback(
    async (file: File): Promise<void> => {
      const importResult = await importBook(file);

      if (importResult.isBulkImport) {
        onBulkImportResult(importResult);
      } else {
        onSingleImportResult(importResult);
      }
    },
    [importBook, onSingleImportResult, onBulkImportResult]
  );

  const onImport = useCallback(
    async (files: File[]): Promise<void> => {
      // use for instead of foreach, because foreach doesnt wait for the awaits
      for (const file of files) {
        await importFile(file);
      }
    },
    [importFile]
  );

  return (
    <Box padding="24px">
      <FancyText variant="h4" textAlign="center" gutterBottom>
        Import a new Book
      </FancyText>
      <Box
        minWidth="50%"
        maxWidth={isMobile ? "100%" : "50%"}
        margin="30px auto 0 auto"
        height={isMobile ? "300px" : "220px"}
      >
        <FileUploadDropzone
          accept={BookFileTypes}
          pickerAccept={BookFilePickerTypes}
          acceptNames={BookFileTypeNames}
          height="100%"
          onFilesChange={onImport}
        />
      </Box>
      <Box
        minWidth="50%"
        maxWidth={isMobile ? "100%" : "50%"}
        margin="30px auto 0 auto"
      >
        <Divider sx={{ my: 5 }}>OR</Divider>
      </Box>
      <Box width="fit-content" margin="30px auto 0 auto">
        <ButtonWithTooltip
          component={NavLink}
          tooltip="Import a book from Amazon via its ASIN"
          variant="contained"
          startIcon={<CloudUploadIcon />}
          to="/library/books/import-from-asin"
        >
          Import From ASIN
        </ButtonWithTooltip>
      </Box>
    </Box>
  );
};

export default ImportBookPage;
