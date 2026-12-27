import type { ReactElement } from "react";

import { CloudTypeDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { useOneDriveStartOAuthFlow } from "../hooks/api/useOneDriveStartOAuthFlow";
import { CloudProviderSection } from "./CloudProviderSection";

export const OneDriveSettings = (): ReactElement => {
  const { mutate: startOAuthFlow } = useOneDriveStartOAuthFlow();

  return (
    <CloudProviderSection
      cloudType={CloudTypeDTO.NUMBER_0}
      startOAuthFlow={startOAuthFlow}
    />
  );
};
