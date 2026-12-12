import ArrowBackIcon from "@mui/icons-material/ArrowBack";

import { ResponsiveDrawer } from "../../../shared/components/base/ResponsiveDrawer";
import type { Chapter } from "../utils/Document";
import TableOfContents from "./TableOfContents";

interface SidebarProps {
  returnUrl: string;
  chapters: Chapter[];
  isCompactLayout: boolean;
  sidebarOpen: boolean;
  closeSidebar: () => void;
  onTocItemSelect?: (item: Chapter) => void;
}

export const Sidebar: React.FC<SidebarProps> = ({
  returnUrl,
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
      actionLink={returnUrl}
      actionText="Back to Library"
      actionIcon={<ArrowBackIcon />}
      disableMobileTopInset
      mobileOverride={isCompactLayout}
    >
      <TableOfContents
        items={chapters}
        onSelectItem={onTocItemSelect}
      />
    </ResponsiveDrawer>
  );
};
