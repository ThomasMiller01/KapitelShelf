import { useNavigate } from "react-router-dom";

/**
 * Go back to the page the user came from.
 * If there is none, e.g. after opening a link in a new tab, go to the fallback url.
 */
export const useGoBack = (fallbackUrl = "/"): (() => void) => {
  const navigate = useNavigate();

  return () => {
    // the router stores the position in its history here, it also survives a reload
    const canGoBack = (window.history.state?.idx ?? 0) > 0;
    if (canGoBack) {
      navigate(-1);
    } else {
      navigate(fallbackUrl, { replace: true });
    }
  };
};
