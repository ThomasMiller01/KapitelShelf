import { App } from "@capacitor/app";

import { restoreAppOrientation } from "./features/reader";
import { IsMobileApp } from "./shared/utils/MobileUtils";

export const InitializeMobile = async (): Promise<void> => {
  if (!IsMobileApp()) {
    return;
  }

  InterceptMobileBackButton();
  await restoreAppOrientation();
};

const InterceptMobileBackButton = (): void => {
  App.addListener("backButton", ({ canGoBack }) => {
    if (canGoBack) {
      window.history.back();
    } else {
      App.exitApp();
    }
  });
};
