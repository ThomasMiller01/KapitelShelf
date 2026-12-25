import {
  Alert,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
} from "@mui/material";
import type { FormEventHandler, ReactElement, ReactNode } from "react";

import { AuthErrorMessage } from "../../../auth/utils/AuthErrorUtils";

interface AccountDialogProps {
  title: string;
  confirmText: string;
  confirmColor?: "primary" | "error" | "warning";
  isPending: boolean;
  error: Error | null;
  onSubmit: FormEventHandler;
  onClose: () => void;
  children: ReactNode;
}

export const AccountDialog = ({
  title,
  confirmText,
  confirmColor = "primary",
  isPending,
  error,
  onSubmit,
  onClose,
  children,
}: AccountDialogProps): ReactElement => (
  <Dialog open onClose={onClose} fullWidth maxWidth="xs">
    <form onSubmit={onSubmit} noValidate>
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <Stack spacing={2}>
          {error && <Alert severity="error">{AuthErrorMessage(error)}</Alert>}
          {children}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button
          type="submit"
          variant="contained"
          color={confirmColor}
          loading={isPending}
        >
          {confirmText}
        </Button>
      </DialogActions>
    </form>
  </Dialog>
);
