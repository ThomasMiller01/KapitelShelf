import NavigateBeforeIcon from "@mui/icons-material/NavigateBefore";
import NavigateNextIcon from "@mui/icons-material/NavigateNext";
import { IconButton } from "@mui/material";
import React from "react";

interface PaginationButtonProps {
  onClick: () => void;
  disabled: boolean;
  direction: "prev" | "next";
  isCompactLayout: boolean;
}

export const PaginationButton: React.FC<PaginationButtonProps> = ({
  onClick,
  disabled,
  direction,
  isCompactLayout,
}) => {
  const Icon = direction === "prev" ? NavigateBeforeIcon : NavigateNextIcon;

  return (
    <IconButton
      aria-label={direction === "prev" ? "Previous page" : "Next page"}
      data-reader-edge={isCompactLayout ? direction : undefined}
      onClick={onClick}
      disabled={disabled}
      size="large"
      disableRipple
      sx={{
        borderTopLeftRadius: direction === "prev" ? "50px" : "10px",
        borderBottomLeftRadius: direction === "prev" ? "50px" : "10px",
        borderTopRightRadius: direction === "prev" ? "10px" : "50px",
        borderBottomRightRadius: direction === "prev" ? "10px" : "50px",
        width: "150px",
        height: "100%",
        "&:hover": {
          backgroundColor: "transparent",
        },
        ...(isCompactLayout && {
          width: "25%",
          maxWidth: "150px",
          position: "absolute",
          left: direction === "prev" ? 5 : "auto",
          right: direction === "next" ? 5 : "auto",
          zIndex: 1,
          pointerEvents: "none",
        }),
      }}
    >
      {!isCompactLayout && <Icon fontSize="large" />}
    </IconButton>
  );
};
