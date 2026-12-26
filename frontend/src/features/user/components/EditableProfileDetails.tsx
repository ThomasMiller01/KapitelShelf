import { yupResolver } from "@hookform/resolvers/yup";
import EditIcon from "@mui/icons-material/Edit";
import {
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import type { ReactNode } from "react";
import { type ReactElement, useEffect, useState } from "react";
import { Controller, useForm, useWatch } from "react-hook-form";

import {
  ProfileImageTypeDTO,
  type UserDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import { IconButtonWithTooltip } from "../../../shared/components/base/IconButtonWithTooltip";
import { GetUserColor, UserProfileColors } from "../utils/UserProfileUtils";
import type { UserFormValues } from "../utils/UserSchema";
import { UserSchema } from "../utils/UserSchema";
import { ColorPicker } from "./ColorPicker";
import { ProfileCard } from "./ProfileCard";
import { ProfileImageList } from "./ProfileImageList";

interface ActionProps {
  name: string;
  onClick: (user: UserDTO | undefined) => void;
  icon?: ReactNode;
}

interface EditableProfileDetailsProps {
  initial?: UserDTO | null;
  confirmAction?: ActionProps;
  cancelAction?: ActionProps;
}

const EditableProfileDetails = ({
  initial,
  confirmAction,
  cancelAction,
}: EditableProfileDetailsProps): ReactElement => {
  const {
    control,
    handleSubmit,
    setValue,
    trigger: triggerValidation,
    formState: { errors, isValid },
  } = useForm({
    resolver: yupResolver(UserSchema),
    mode: "onBlur",
    defaultValues: {
      username: initial?.username ?? "",
      image: initial?.image,
      color: initial?.color ?? GetUserColor(initial?.username),
    },
  });

  useEffect(() => {
    // run validation on mount
    triggerValidation();
  }, [triggerValidation, initial]);

  const onSubmit = (data: UserFormValues): void => {
    if (confirmAction === undefined) {
      return;
    }

    const user: UserDTO = {
      username: data.username,
      image: data.image,
      color: data.color,
    };

    confirmAction.onClick(user);
  };

  // the card is a live preview of the selected image and color
  const image =
    useWatch({ control, name: "image" }) ?? ProfileImageTypeDTO.NUMBER_0;
  const color = useWatch({ control, name: "color" }) ?? "";

  const [selectImageOpen, setSelectImageOpen] = useState(false);

  return (
    <form onSubmit={handleSubmit(onSubmit)}>
      <ProfileCard
        image={image}
        color={color}
        avatarAction={
          <IconButtonWithTooltip
            tooltip="Change Image"
            aria-label="Change Image"
            size="small"
            onClick={() => setSelectImageOpen(true)}
            sx={{
              bgcolor: "background.paper",
              border: "1px solid",
              borderColor: "divider",
              "&:hover": { bgcolor: "background.default" },
            }}
          >
            <EditIcon fontSize="small" />
          </IconButtonWithTooltip>
        }
        footer={
          <>
            <Box sx={{ px: 2, pt: 1, pb: 2 }}>
              <Typography variant="body2" color="text.secondary" gutterBottom>
                Color
              </Typography>
              <ColorPicker
                colors={UserProfileColors}
                value={color}
                onChange={(value) => setValue("color", value)}
              />
            </Box>
            <Divider />
            <Stack
              direction="row"
              justifyContent="end"
              gap={1}
              sx={{ px: 2, py: 1.5 }}
            >
              {confirmAction && (
                <ActionButton
                  action={confirmAction}
                  disabled={!isValid}
                  variant="contained"
                  isSubmit
                />
              )}
              {cancelAction && (
                <ActionButton action={cancelAction} variant="outlined" />
              )}
            </Stack>
          </>
        }
      >
        <Controller
          name="username"
          control={control}
          render={({ field }) => (
            <TextField
              {...field}
              label="Username"
              variant="filled"
              fullWidth
              error={Boolean(errors.username)}
              helperText={errors.username?.message}
            />
          )}
        />
      </ProfileCard>
      <SelectImageDialog
        open={selectImageOpen}
        value={image}
        profileColor={color}
        onSelect={(value) => {
          setSelectImageOpen(false);
          setValue("image", value);
        }}
        onClose={() => setSelectImageOpen(false)}
      />
    </form>
  );
};

const ActionButton = ({
  action,
  disabled = false,
  variant = "contained",
  isSubmit = false,
}: {
  action: ActionProps;
  disabled?: boolean;
  variant?: "contained" | "outlined";
  isSubmit?: boolean;
}): ReactElement => (
  <Button
    variant={variant}
    startIcon={action.icon}
    type={isSubmit ? "submit" : "button"}
    onClick={
      !isSubmit && action.onClick !== undefined
        ? (): void => action.onClick(undefined)
        : undefined
    }
    disabled={disabled}
    sx={{
      alignItems: "start",
      width: "fit-content",
      height: "fit-content",
      whiteSpace: "nowrap",
    }}
  >
    {action.name}
  </Button>
);

interface SelectImageDialogProps {
  open: boolean;
  value: ProfileImageTypeDTO;
  profileColor: string;
  onSelect: (image: ProfileImageTypeDTO) => void;
  onClose: () => void;
}

const SelectImageDialog = ({
  open,
  value,
  profileColor,
  onSelect,
  onClose,
}: SelectImageDialogProps): ReactElement => (
  <Dialog open={open} onClose={onClose} maxWidth="md" fullWidth>
    <DialogTitle>Select a profile image</DialogTitle>
    <DialogContent dividers>
      <ProfileImageList
        value={value}
        onClick={onSelect}
        profileColor={profileColor}
      />
    </DialogContent>
    <DialogActions>
      <Button onClick={onClose}>Cancel</Button>
    </DialogActions>
  </Dialog>
);

export default EditableProfileDetails;
