import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import { Box, Button, Collapse, Typography } from "@mui/material";
import { type ReactElement, type ReactNode, useState } from "react";

interface SettingGroupProps {
  title: string;
  // hides settings that are rarely needed, until they are expanded
  collapsible?: boolean;
  children: ReactNode;
}

/**
 * Settings that belong together inside of a section.
 */
export const SettingGroup = ({
  title,
  collapsible = false,
  children,
}: SettingGroupProps): ReactElement => {
  // stays open when it becomes collapsible, it could be in use
  const [isExpanded, setIsExpanded] = useState(!collapsible);
  const isOpen = isExpanded || !collapsible;

  return (
    <Box sx={{ mt: 2 }}>
      <Typography
        variant="overline"
        component="h3"
        color="text.secondary"
        sx={{ px: 2, lineHeight: 2 }}
      >
        {title}
      </Typography>
      <Collapse in={isOpen}>{children}</Collapse>
      {collapsible && (
        <Box sx={{ pl: 2.5 }}>
          <Button
            size="small"
            onClick={() => setIsExpanded(!isExpanded)}
            aria-expanded={isOpen}
            aria-label={`${isOpen ? "Hide" : "Show"} ${title}`}
            endIcon={
              <ExpandMoreIcon
                sx={{
                  transition: "transform 0.2s",
                  transform: isOpen ? "rotate(180deg)" : undefined,
                }}
              />
            }
            sx={{
              typography: "overline",
              lineHeight: 2,
              px: 2,
            }}
          >
            {isOpen ? "Show less" : "Show more"}
          </Button>
        </Box>
      )}
    </Box>
  );
};
