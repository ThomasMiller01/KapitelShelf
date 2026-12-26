import { App } from "@capacitor/app";
import { useEffect, useRef } from "react";
import { useNavigate } from "react-router-dom";

import { useAuth } from "../../../shared/hooks/useAuth";
import { IsMobileApp } from "../../../shared/utils/MobileUtils";
import { TakeAppLoginVerifier } from "../utils/AppLoginUtils";
import { AuthErrorCode } from "../utils/AuthErrorUtils";

/**
 * Complete an external login when the browser returns to the mobile app.
 */
export const useAppLogin = (): void => {
  const { completeAppLogin } = useAuth();
  const navigate = useNavigate();

  const handleUrl = async (url: string): Promise<void> => {
    const params = new URL(url).searchParams;
    const code = params.get("code");
    const error = params.get("error");

    // cloud storages and the logout also return to the app, but without a result
    if (!code && !error) {
      return;
    }

    // ignore results of logins that were not started here, or are already completed
    const verifier = TakeAppLoginVerifier();
    if (!verifier) {
      return;
    }

    let errorCode = error;
    if (code) {
      errorCode = await completeAppLogin(code, verifier).then(
        () => null,
        AuthErrorCode
      );
    }

    if (errorCode) {
      navigate(`/login?error=${encodeURIComponent(errorCode)}`, {
        replace: true,
      });
    }
  };

  // always use the latest handler, without registering the listener again
  const handleUrlRef = useRef(handleUrl);
  useEffect(() => {
    handleUrlRef.current = handleUrl;
  });

  useEffect(() => {
    if (!IsMobileApp()) {
      return;
    }

    const listener = App.addListener(
      "appUrlOpen",
      ({ url }) => void handleUrlRef.current(url)
    );

    // the app was closed in the meantime, and is started by the browser
    void App.getLaunchUrl().then((launch) => {
      if (launch?.url) {
        void handleUrlRef.current(launch.url);
      }
    });

    return (): void => void listener.then((x) => x.remove());
  }, []);
};
