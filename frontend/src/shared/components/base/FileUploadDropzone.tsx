import CloudUploadIcon from "@mui/icons-material/CloudUpload";
import {
  Box,
  Stack,
  type SxProps,
  type Theme,
  Typography,
  useTheme,
} from "@mui/material";
import { useSnackbar } from "notistack";
import { type ReactElement, useMemo } from "react";
import { ErrorCode, type FileRejection, useDropzone } from "react-dropzone";

export const baseStyle = (theme: Theme): SxProps<Theme> => ({
  flex: 1,
  display: "flex",
  alignItems: "center",
  padding: theme.spacing(2.5),
  borderWidth: 2,
  borderRadius: "10px",
  borderColor: theme.palette.divider,
  borderStyle: "dashed",
  backgroundColor: theme.palette.background.paper,
  color: theme.palette.text.secondary,
  outline: "none",
  transition: "border .24s ease-in-out",
  cursor: "pointer",
});

export const focusedStyle = (theme: Theme): SxProps<Theme> => ({
  borderColor: theme.palette.primary.main,
});

export const acceptStyle = (theme: Theme): SxProps<Theme> => ({
  borderColor: theme.palette.success.main,
});

export const rejectStyle = (theme: Theme): SxProps<Theme> => ({
  borderColor: theme.palette.error.main,
});

interface FileUploadDropzoneProps {
  onFileChange?: (file: File) => void;
  onFilesChange?: (files: File[]) => void;
  accept?: string[];
  /** Types offered by the file picker, defaults to `accept`. */
  pickerAccept?: string[];
  /** Readable names of the accepted types, shown to the user. */
  acceptNames?: string[];
  height?: string;
}

const FileUploadDropzone = ({
  onFileChange,
  onFilesChange,
  accept = [],
  pickerAccept = accept,
  acceptNames = [],
  height = "fit-content",
}: FileUploadDropzoneProps): ReactElement => {
  const { enqueueSnackbar } = useSnackbar();
  const theme = useTheme();

  const onDrop = (files: File[], rejections: FileRejection[]): void => {
    rejections
      .filter((rejection) =>
        rejection.errors.some((x) => x.code === ErrorCode.FileInvalidType),
      )
      .forEach(() => {
        const allowed = acceptNames.length > 0 ? acceptNames : accept;
        enqueueSnackbar(`Invalid file type, allowed: ${allowed.join(", ")}`, {
          variant: "warning",
        });
      });

    if (files.length === 0) {
      return;
    }

    if (onFilesChange !== undefined) {
      onFilesChange(files);
    } else if (onFileChange !== undefined) {
      onFileChange(files[0]);
    }
  };

  const { getRootProps, getInputProps, isFocused, isDragAccept, isDragReject } =
    useDropzone({
      onDrop,
      accept: accept.reduce(
        (dict, key) => ({ [key]: [], ...dict }),
        {} as Record<string, string[]>,
      ),
      maxFiles: onFilesChange !== undefined ? 0 : 1,
      multiple: onFilesChange !== undefined,
    });

  const style = useMemo(
    () => ({
      ...baseStyle(theme),
      ...(isFocused ? focusedStyle(theme) : {}),
      ...(isDragAccept ? acceptStyle(theme) : {}),
      ...(isDragReject ? rejectStyle(theme) : {}),
    }),
    [isFocused, isDragAccept, isDragReject, theme],
  );

  return (
    <Box {...getRootProps()} sx={style} justifyContent="center" height={height}>
      <input {...getInputProps({ accept: pickerAccept.join(",") })} />
      <Stack spacing={acceptNames.length > 0 ? 2 : 4} alignItems="center">
        <Typography textAlign="center" fontSize="1.1rem">
          Drag & drop {onFilesChange !== undefined ? "files" : "a file"} here,
          or click to select {onFilesChange !== undefined ? "files" : "a file"}
        </Typography>
        <CloudUploadIcon sx={{ fontSize: "2.5rem" }} />
        {acceptNames.length > 0 && (
          <Typography textAlign="center" variant="subtitle2">
            Supported: .{acceptNames.join(", .")}
          </Typography>
        )}
      </Stack>
    </Box>
  );
};

export default FileUploadDropzone;
