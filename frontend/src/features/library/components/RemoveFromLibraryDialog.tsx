import type { ReactElement } from "react";

import ConfirmDialog from "../../../shared/components/base/feedback/ConfirmDialog";

interface RemoveFromLibraryDialogProps {
  open: boolean;
  // e.g. the name of the series
  subject: string;
  onCancel: () => void;
  onConfirm: () => void;
}

/**
 * Confirm to remove series from the own library, and explain that nothing is deleted.
 */
export const RemoveFromLibraryDialog = ({
  open,
  subject,
  onCancel,
  onConfirm,
}: RemoveFromLibraryDialogProps): ReactElement => (
  <ConfirmDialog
    open={open}
    onCancel={onCancel}
    onConfirm={onConfirm}
    title="Remove from my library"
    description={`Remove ${subject} from your library? All books of the series disappear from it. Nothing is deleted: your ratings and reading progress are kept, and you can add the series again under "All books".`}
    confirmText="Remove"
    confirmColor="warning"
  />
);
