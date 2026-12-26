import { Browser } from "@capacitor/browser";
import { Capacitor, CapacitorCookies } from "@capacitor/core";
import { FileTransfer } from "@capacitor/file-transfer";
import { Directory, Filesystem } from "@capacitor/filesystem";
import { StatusBar, Style } from "@capacitor/status-bar";

const API_BASE_KEY = "kapitelshelf.mobile.api-base-url";
export const MOBILE_APP_TOP_INSET = "30px";
export const MOBILE_APP_BOTTOM_INSET = "10px";

export type MobileColorMode = "light" | "dark";

export const IsMobileApp = (): boolean => Capacitor.getPlatform() !== "web";

export const SetMobileApiBaseUrl = (url: string): void => {
  localStorage.setItem(API_BASE_KEY, url);
};

export const ClearMobileApiBaseUrl = (): void => {
  localStorage.removeItem(API_BASE_KEY);
};

/**
 * Forget the backend and its session, then ask for a new backend url.
 */
export const ChangeMobileApiBaseUrl = async (): Promise<void> => {
  // also works if the old backend is not reachable
  await CapacitorCookies.clearAllCookies();
  ClearMobileApiBaseUrl();
  window.location.reload();
};

/**
 * Open a page outside of KapitelShelf, which returns here afterwards.
 */
export const OpenExternalPage = async (url: string): Promise<void> => {
  if (IsMobileApp()) {
    await Browser.open({ url });
  } else {
    window.location.assign(url);
  }
};

/**
 * Save a file of the api on the device. The browser cannot do this, because it is not logged in.
 */
export const DownloadMobileFile = async (
  url: string,
  fileName: string,
): Promise<void> => {
  const { uri } = await Filesystem.getUri({
    directory: Directory.Documents,
    path: fileName.replace(/[\\/:*?"<>|]/g, "_"),
  });

  // sends the login cookie of the app
  await FileTransfer.downloadFile({ url, path: uri });
};

export const GetMobileApiBaseUrl = (): string | null =>
  localStorage.getItem(API_BASE_KEY);

export const IsMobileApiBaseUrlConfigured = (): boolean =>
  GetMobileApiBaseUrl() !== null;

export const ApplyModeToMobile = async (
  mode: MobileColorMode,
): Promise<void> => {
  if (!IsMobileApp()) {
    return;
  }

  await StatusBar.setStyle({
    style: mode === "dark" ? Style.Dark : Style.Light,
  });
  await StatusBar.setBackgroundColor({
    color: mode === "dark" ? "#000000" : "#ffffff",
  });
};

export const HideMobileStatusBar = async (): Promise<void> => {
  if (!IsMobileApp()) {
    return;
  }

  await StatusBar.hide();
};

export const ShowMobileStatusBar = async (): Promise<void> => {
  if (!IsMobileApp()) {
    return;
  }

  await StatusBar.show();
};

export function IsValidUrl(input: string | null): boolean {
  if (input === null) {
    return false;
  }

  try {
    // URL() throws when invalid and also enforces absolute URLs (with protocol)
    const u = new URL(input);
    return Boolean(u.protocol === "http:" || u.protocol === "https:");
  } catch {
    return false;
  }
}
