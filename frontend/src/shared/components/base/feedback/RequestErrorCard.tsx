import { Box, Button, Stack, Typography } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

import errorImage from "../../../../assets/error.png";

interface RequestErrorCardProps {
  useImage?: boolean;
  itemName: string;
  actionText?: string;
  subtitle?: string;
  onRetry?: () => void;
  small?: boolean;
  secondAction?: (() => void) | null;
  secondActionText?: string | null;
  // additional actions, shown next to the retry button
  children?: ReactNode;
}

export const RequestErrorCard = ({
  useImage = false,
  itemName,
  actionText = "load",
  subtitle = "Please check your internet connection or try again later.",
  onRetry,
  small = false,
  secondAction = null,
  secondActionText = null,
  children,
}: RequestErrorCardProps): ReactElement => (
  <Box
    sx={{
      display: "flex",
      flexDirection: "column",
      alignItems: "center",
      justifyContent: "center",
      height: "100%",
      py: small ? 1 : 10,
    }}
  >
    {useImage && (
      <img
        src={errorImage}
        alt="Error"
        width={140}
        style={{ marginBottom: "10px" }}
      />
    )}
    <Typography variant="h5" color="error" gutterBottom>
      Failed to {actionText} {itemName}.
    </Typography>
    <Typography variant="body1" color="text.secondary" mb={small ? 2 : 3}>
      {subtitle}
    </Typography>
    <Stack direction="row" spacing={2}>
      {onRetry && (
        <Button variant="outlined" onClick={onRetry}>
          Retry
        </Button>
      )}
      {secondAction && secondActionText && (
        <Button variant="contained" onClick={secondAction} color="secondary">
          {secondActionText}
        </Button>
      )}
      {children}
    </Stack>
  </Box>
);
