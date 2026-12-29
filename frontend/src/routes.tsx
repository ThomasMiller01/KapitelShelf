import type { ReactElement } from "react";
import { Navigate, useRoutes } from "react-router-dom";

import { RequireAdmin, RequireAuth, useAppLogin } from "./features/auth";
import { LoginPage } from "./pages/auth/LoginPage";
import { SetupPage } from "./pages/auth/SetupPage";
import BookDetailPage from "./pages/book/BookDetailPage";
import CreateBookPage from "./pages/book/CreateBookPage";
import EditBookDetailPage from "./pages/book/EditBookDetailPage";
import ImportBookFromASINPage from "./pages/book/ImportBookFromASINPage";
import ImportBookPage from "./pages/book/ImportBookPage";
import ReadBookPage from "./pages/book/ReadBookPage";
import { ConfigureMobileBackendUrlPage } from "./pages/ConfigureMobileBackendUrlPage";
import HomePage from "./pages/HomePage";
import LibraryPage from "./pages/LibraryPage";
import NotificationDetailPage from "./pages/notifications/NotificationDetailPage";
import { NotificationsPage } from "./pages/notifications/NotificationsPage";
import { CreateProfilePage } from "./pages/profile/CreateProfilePage";
import { EditProfilePage } from "./pages/profile/EditProfilePage";
import { SelectProfilePage } from "./pages/profile/SelectProfilePage";
import { ViewProfilePage } from "./pages/profile/ViewProfilePage";
import SearchResultsPage from "./pages/SearchResultsPage";
import EditSeriesDetailPage from "./pages/series/EditSeriesDetailPage";
import SeriesDetailPage from "./pages/series/SeriesDetailPage";
import { AboutPage } from "./pages/settings/AboutPage";
import { AccountsPage } from "./pages/settings/AccountsPage";
import { CloudStorageDetailPage } from "./pages/settings/CloudStorageDetailPage";
import { CloudStoragesPage } from "./pages/settings/CloudStoragesPage";
import { ManageLibraryPage } from "./pages/settings/ManageLibrary";
import { McpPage } from "./pages/settings/McpPage";
import { SettingsPage } from "./pages/settings/SettingsPage";
import { TasksPage } from "./pages/settings/TasksPage";
import { ShelfDetailPage } from "./pages/shelves/ShelfDetailPage";
import { ShelvesPage } from "./pages/shelves/ShelvesPage";
import { WatchlistPage } from "./pages/WatchlistPage";
import { MainLayout } from "./shared/components/layout/MainLayout";
import { SettingsLayout } from "./shared/components/layout/SettingsLayout";
import { useGlobalApiPoller } from "./shared/hooks/api/useGlobalApiPoller";
import { useSessionStart } from "./shared/hooks/api/useSessionStart";
import { useUserProfile } from "./shared/hooks/useUserProfile";
import {
  IsMobileApiBaseUrlConfigured,
  IsMobileApp,
} from "./shared/utils/MobileUtils";

const AppRoutes = (): ReactElement | null => {
  const { profile } = useUserProfile();

  // singletons
  useGlobalApiPoller();
  useSessionStart();
  useAppLogin();

  return useRoutes(
    IsMobileApp() && !IsMobileApiBaseUrlConfigured()
      ? // require mobile app to configure backend URL first, doesnt affect web
        [{ path: "*", element: <ConfigureMobileBackendUrlPage /> }]
      : // then show normal routes
        [
          { path: "/login", element: <LoginPage /> },
          { path: "/setup", element: <SetupPage /> },
          {
            path: "/",
            element: (
              <RequireAuth>
                {profile === null ? <SelectProfilePage /> : <MainLayout />}
              </RequireAuth>
            ),
            children: [
              { index: true, element: <HomePage /> },
              { path: "profile", element: <ViewProfilePage /> },
              { path: "profile/edit", element: <EditProfilePage /> },
              { path: "library", element: <LibraryPage /> },
              {
                path: "library/series/:seriesId",
                element: <SeriesDetailPage />,
              },
              {
                path: "library/series/:seriesId/edit",
                element: <EditSeriesDetailPage />,
              },
              { path: "library/books/:bookId", element: <BookDetailPage /> },
              {
                path: "library/books/:bookId/edit",
                element: <EditBookDetailPage />,
              },
              {
                path: "library/books/create",
                element: <CreateBookPage />,
              },
              { path: "library/books/import", element: <ImportBookPage /> },
              {
                path: "library/books/import-from-asin",
                element: <ImportBookFromASINPage />,
              },
              { path: "library/shelves", element: <ShelvesPage /> },
              {
                path: "library/shelves/:shelfId",
                element: <ShelfDetailPage />,
              },
              { path: "search", element: <SearchResultsPage /> },
              { path: "watchlist", element: <WatchlistPage /> },
              { path: "notifications", element: <NotificationsPage /> },
              {
                path: "notifications/:notificationId",
                element: <NotificationDetailPage />,
              },
              {
                path: "settings",
                element: <SettingsLayout />,
                children: [
                  {
                    path: "general",
                    element: (
                      <RequireAdmin>
                        <SettingsPage />
                      </RequireAdmin>
                    ),
                  },
                  {
                    path: "accounts",
                    element: (
                      <RequireAdmin>
                        <AccountsPage />
                      </RequireAdmin>
                    ),
                  },
                  { path: "about", element: <AboutPage /> },
                  { path: "mcp", element: <McpPage /> },
                  {
                    path: "tasks",
                    element: <TasksPage />,
                  },
                  {
                    path: "cloudstorages",
                    element: <CloudStoragesPage />,
                  },
                  {
                    path: "cloudstorages/:storageId",
                    element: <CloudStorageDetailPage />,
                  },
                  {
                    path: "manage-library",
                    children: [
                      {
                        index: true,
                        element: <Navigate to="series" replace />,
                      },
                      {
                        path: ":section",
                        element: <ManageLibraryPage />,
                      },
                    ],
                  },
                ],
              },
            ],
          },
          {
            path: "/read",
            element: (
              <RequireAuth>
                {profile === null ? (
                  <SelectProfilePage />
                ) : (
                  <MainLayout minimal disableMobileTopInset />
                )}
              </RequireAuth>
            ),
            children: [
              {
                path: ":bookId",
                element: <ReadBookPage />,
              },
            ],
          },
          {
            path: "/create-user-profile",
            element: (
              <RequireAuth>
                <CreateProfilePage />
              </RequireAuth>
            ),
          },
        ],
  );
};

export default AppRoutes;
