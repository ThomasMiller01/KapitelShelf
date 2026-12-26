import LogoutIcon from "@mui/icons-material/Logout";
import { Button, type ButtonProps } from "@mui/material";
import type { ReactElement } from "react";

import { useLogout } from "../hooks/useLogout";

type LogoutButtonProps = Pick<
  ButtonProps,
  "children" | "size" | "sx" | "color" | "variant"
>;

export const LogoutButton = ({
  children = "Log out",
  ...props
}: LogoutButtonProps): ReactElement => {
  const { mutate: logout, isPending } = useLogout();

  return (
    <Button
      {...props}
      startIcon={<LogoutIcon />}
      onClick={() => logout()}
      loading={isPending}
      loadingPosition="start"
    >
      {children}
    </Button>
  );
};
