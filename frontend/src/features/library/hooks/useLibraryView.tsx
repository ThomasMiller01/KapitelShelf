import { useSearchParams } from "react-router-dom";

import { useUserProfile } from "../../../shared/hooks/useUserProfile";

export const MY_LIBRARY = "mine";
export const ALL_BOOKS = "all";

const VIEW_PARAM = "view";

interface LibraryView {
  // MY_LIBRARY, ALL_BOOKS or the id of another profile
  view: string;
  // undefined shows all books
  libraryUserId: string | undefined;
  setView: (view: string) => void;
  // keeps the current view when navigating to the url
  withView: (url: string) => string;
}

/**
 * Whose books are shown. It is part of the url, so it is kept when navigating back or reloading.
 */
export const useLibraryView = (): LibraryView => {
  const { profile } = useUserProfile();
  const [searchParams, setSearchParams] = useSearchParams();

  const param = searchParams.get(VIEW_PARAM);
  const view = !param || param === profile?.id ? MY_LIBRARY : param;

  const setView = (newView: string): void =>
    setSearchParams(
      (params) => {
        if (newView === MY_LIBRARY) {
          params.delete(VIEW_PARAM);
        } else {
          params.set(VIEW_PARAM, newView);
        }
        // the other view may have fewer pages
        params.delete("page");
        return params;
      },
      { replace: true },
    );

  const withView = (url: string): string =>
    view === MY_LIBRARY
      ? url
      : `${url}${url.includes("?") ? "&" : "?"}${VIEW_PARAM}=${view}`;

  return {
    view,
    libraryUserId:
      view === ALL_BOOKS
        ? undefined
        : view === MY_LIBRARY
          ? profile?.id
          : view,
    setView,
    withView,
  };
};
