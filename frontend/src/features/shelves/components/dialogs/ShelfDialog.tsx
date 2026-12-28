import { yupResolver } from "@hookform/resolvers/yup";
import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
} from "@mui/material";
import type { ReactElement } from "react";
import { useForm } from "react-hook-form";

import type { ShelfDTO } from "../../../../lib/api/KapitelShelf.Api/api";
import { useShelfMutation } from "../../hooks/api/useShelfMutation";
import { type ShelfFormValues, ShelfSchema } from "../../utils/ShelfSchema";

interface ShelfDialogProps {
  // edit this shelf, otherwise create a new one
  shelf?: ShelfDTO;
  onSaved?: (shelf: ShelfDTO) => void;
  onClose: () => void;
}

export const ShelfDialog = ({
  shelf,
  onSaved,
  onClose,
}: ShelfDialogProps): ReactElement => {
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm({
    resolver: yupResolver(ShelfSchema),
    defaultValues: {
      name: shelf?.name ?? "",
      description: shelf?.description ?? "",
    },
  });

  const { mutate: save, isPending } = useShelfMutation(
    shelf ? "Updating shelf" : "Creating shelf",
    async (api, userId, values: ShelfFormValues) => {
      const { data } = shelf?.id
        ? await api.shelvesShelfIdPut(shelf.id, userId, values)
        : await api.shelvesPost(userId, values);
      return data;
    },
  );

  const onSubmit = (values: ShelfFormValues): void =>
    save(values, {
      onSuccess: (saved) => {
        onSaved?.(saved);
        onClose();
      },
    });

  return (
    <Dialog
      open
      onClose={onClose}
      fullWidth
      maxWidth="xs"
      slotProps={{ paper: { sx: { borderRadius: "20px" } } }}
    >
      <form onSubmit={handleSubmit(onSubmit)} noValidate>
        <DialogTitle fontWeight={600}>
          {shelf ? "Edit shelf" : "New shelf"}
        </DialogTitle>
        <DialogContent>
          <Stack spacing={2} pt={1}>
            <TextField
              {...register("name")}
              label="Name"
              variant="filled"
              autoFocus
              error={Boolean(errors.name)}
              helperText={errors.name?.message}
            />
            <TextField
              {...register("description")}
              label="Description (optional)"
              variant="filled"
              multiline
              minRows={2}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="contained" loading={isPending}>
            {shelf ? "Save" : "Create"}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  );
};
