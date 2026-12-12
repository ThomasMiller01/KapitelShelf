import { useEffect, useRef } from "react";

import { useReaderTheme } from "../../components/ThemeProvider";
import {
  lockCurrentReaderOrientation,
  restoreAppOrientation,
  restoreReaderOrientation,
  unlockReaderOrientation,
} from "./readerOrientation";

export const useReaderOrientation = (): void => {
  const { readerRotationEnabled } = useReaderTheme();
  const isInitialMountRef = useRef(true);
  const readerRotationEnabledOnMountRef = useRef(readerRotationEnabled);

  useEffect(() => {
    if (readerRotationEnabledOnMountRef.current) {
      void restoreReaderOrientation();
    }
  }, []);

  useEffect(() => {
    if (isInitialMountRef.current) {
      isInitialMountRef.current = false;
      return;
    }

    if (readerRotationEnabled) {
      void lockCurrentReaderOrientation();
      return;
    }

    void unlockReaderOrientation();
  }, [readerRotationEnabled]);

  useEffect(() => () => {
      void restoreAppOrientation();
    }, []);
};
