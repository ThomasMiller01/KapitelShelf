import { Container, Paper, Stack } from "@mui/material";
import type { ReactElement, ReactNode } from "react";

import FancyText from "../../../shared/components/FancyText";
import { ChangeApiUrlButton } from "../../../shared/components/mobile/ChangeApiUrlButton";

interface AuthCardProps {
  title: string;
  children: ReactNode;
}

export const AuthCard = ({ title, children }: AuthCardProps): ReactElement => (
  <Container
    maxWidth="xs"
    sx={{
      minHeight: "90vh",
      display: "flex",
      alignItems: "center",
      justifyContent: "center",
    }}
  >
    <Paper elevation={3} sx={{ p: 3, width: "100%" }}>
      <Stack spacing={2.5}>
        <FancyText variant="h4">{title}</FancyText>
        {children}
        <ChangeApiUrlButton
          sx={{ alignSelf: "center", mt: "30px !important" }}
        />
      </Stack>
    </Paper>
  </Container>
);
