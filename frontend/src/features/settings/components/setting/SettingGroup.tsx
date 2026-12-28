import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import { Box, Button, Collapse, Stack, Typography } from "@mui/material";
import { type ReactElement, type ReactNode, useState } from "react";

interface SettingGroupProps {
  title: string;
  // shown in front of the title
  icon?: ReactNode;
  // hides settings that are rarely needed, until they are expanded
  collapsible?: boolean;
  children: ReactNode;
}

/**
 * Settings that belong together inside of a section.
 */
export const SettingGroup = ({
  title,
  icon,
  collapsible = false,
  children,
}: SettingGroupProps): ReactElement => {
  // stays open when it becomes collapsible, it could be in use
  const [isExpanded, setIsExpanded] = useState(!collapsible);
  const isOpen = isExpanded || !collapsible;

  return (
    <Box sx={{ mt: 2 }}>
      <Stack
        direction="row"
        spacing={0.75}
        alignItems="center"
        sx={{ px: 2, color: "text.secondary" }}
      >
        {icon}
        <Typography variant="overline" component="h3" sx={{ lineHeight: 2 }}>
          {title}
        </Typography>
      </Stack>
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
