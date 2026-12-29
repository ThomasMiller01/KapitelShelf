import { createContext, useContext, useMemo, useState } from "react";

import {
  AccessTokensApi,
  AccountsApi,
  AuthApi,
  AuthorsApi,
  BooksApi,
  CategoriesApi,
  CloudStorageApi,
  HooksApi,
  MetadataApi,
  NotificationsApi,
  OneDriveApi,
  SeriesApi,
  SettingsApi,
  SetupApi,
  ShelvesApi,
  TagsApi,
  TasksApi,
  TranslationApi,
  UsersApi,
  VersionApi,
  WatchlistApi,
} from "../../lib/api/KapitelShelf.Api/api";
import { Configuration } from "../../lib/api/KapitelShelf.Api/configuration";
import { GetMobileApiBaseUrl, IsMobileApp } from "../utils/MobileUtils";

export interface ApiClients {
  accessTokens: AccessTokensApi;
  accounts: AccountsApi;
  auth: AuthApi;
  setup: SetupApi;
  books: BooksApi;
  series: SeriesApi;
  version: VersionApi;
  metadata: MetadataApi;
  users: UsersApi;
  tasks: TasksApi;
  cloudstorages: CloudStorageApi;
  onedrive: OneDriveApi;
  settings: SettingsApi;
  shelves: ShelvesApi;
  watchlist: WatchlistApi;
  notifications: NotificationsApi;
  hooks: HooksApi;
  authors: AuthorsApi;
  categories: CategoriesApi;
  tags: TagsApi;
  translation: TranslationApi;
}

interface ApiContextData {
  clients: ApiClients;
  basePath: string;
  setBasePath: (newUrl: string) => void;
}

interface ApiProviderProps {
  children: React.ReactNode;
}

const ApiProviderContext = createContext<ApiContextData | undefined>(undefined);

export const ApiProvider: React.FC<ApiProviderProps> = ({ children }) => {
  const InitialBasePath = (): string => {
    // load mobile api base path from localstorage
    if (IsMobileApp()) {
      return GetMobileApiBaseUrl() ?? "";
    }

    // use environment variable for web
    return import.meta.env.VITE_KAPITELSHELF_API ?? "";
  };

  const [basePath, setBasePath] = useState(InitialBasePath());

  // memoize Configuration and all client instances when basePath changes
  const clients: ApiClients = useMemo(() => {
    const config = new Configuration({
      basePath,
      // send the login cookie
      baseOptions: { withCredentials: true },
    });

    return {
      accessTokens: new AccessTokensApi(config),
      accounts: new AccountsApi(config),
      auth: new AuthApi(config),
      setup: new SetupApi(config),
      books: new BooksApi(config),
      series: new SeriesApi(config),
      version: new VersionApi(config),
      metadata: new MetadataApi(config),
      users: new UsersApi(config),
      tasks: new TasksApi(config),
      cloudstorages: new CloudStorageApi(config),
      onedrive: new OneDriveApi(config),
      settings: new SettingsApi(config),
      shelves: new ShelvesApi(config),
      watchlist: new WatchlistApi(config),
      notifications: new NotificationsApi(config),
      hooks: new HooksApi(config),
      authors: new AuthorsApi(config),
      categories: new CategoriesApi(config),
      tags: new TagsApi(config),
      translation: new TranslationApi(config),
    };
  }, [basePath]);

  return (
    <ApiProviderContext.Provider value={{ clients, basePath, setBasePath }}>
      {children}
    </ApiProviderContext.Provider>
  );
};

export function useApi(): ApiContextData {
  const ctx = useContext(ApiProviderContext);
  if (!ctx) {
    throw new Error("useApi must be used within <ApiProvider>");
  }

  return ctx;
}
