import type { ReactElement } from "react";
import { useParams } from "react-router-dom";

import { ShelfDetails } from "../../features/shelves";

export const ShelfDetailPage = (): ReactElement => {
  const { shelfId = "" } = useParams<{ shelfId: string }>();

  return <ShelfDetails key={shelfId} shelfId={shelfId} />;
};
