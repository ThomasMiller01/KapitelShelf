import ArrowBackIcon from "@mui/icons-material/ArrowBack";

import { ResponsiveDrawer } from "../../../shared/components/base/ResponsiveDrawer";
import type { Chapter } from "../utils/Document";
import TableOfContents from "./TableOfContents";

interface SidebarProps {
  goBack: () => void;
  chapters: Chapter[];
  isCompactLayout: boolean;
  sidebarOpen: boolean;
  closeSidebar: () => void;
  onTocItemSelect?: (item: Chapter) => void;
}

export const Sidebar: React.FC<SidebarProps> = ({
  goBack,
  chapters,
  isCompactLayout,
  sidebarOpen,
  closeSidebar,
  onTocItemSelect: onTocItemSelectBase,
}) => {
  const onTocItemSelect = (item: Chapter): void => {
    closeSidebar();
    onTocItemSelectBase?.(item);
  };

  return (
    <ResponsiveDrawer
      open={sidebarOpen}
      onClose={closeSidebar}
      onAction={goBack}
      actionText="Back"
      actionIcon={<ArrowBackIcon />}
      mobileOverride={isCompactLayout}
    >
      <TableOfContents items={chapters} onSelectItem={onTocItemSelect} />
    </ResponsiveDrawer>
  );
};
