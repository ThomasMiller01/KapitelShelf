import type { BookDTO } from "../../lib/api/KapitelShelf.Api/api";
import { GetMobileApiBaseUrl, IsMobileApp } from "./MobileUtils";

export const UrlToFile = async (url: string): Promise<File> => {
  const fileName = url.split("/").pop() ?? "unknown";

  // send the login cookie, but only to the api
  const APIUrl = IsMobileApp()
    ? GetMobileApiBaseUrl()
    : import.meta.env.VITE_KAPITELSHELF_API;
  const isApiUrl = Boolean(APIUrl) && url.startsWith(`${APIUrl}/`);

  const res = await fetch(url, {
    credentials: isApiUrl ? "include" : "same-origin",
  });
  const blob = await res.blob();

  return new File([blob], fileName, { type: blob.type });
};

export const FormatFileSize = (bytes: number | undefined): string => {
  const units = ["B", "KB", "MB", "GB"];

  let size = bytes ?? 0;
  let unit = 0;
  while (size >= 1024 && unit < units.length - 1) {
    size /= 1024;
    unit++;
  }

  return `${unit === 0 ? size : size.toFixed(1)} ${units[unit]}`;
};

export const CoverUrl = (book: BookDTO | undefined): string | undefined => {
  if (book === undefined || book?.cover === undefined || book?.cover === null) {
    return undefined;
  }

  const APIUrl = IsMobileApp()
    ? GetMobileApiBaseUrl()
    : import.meta.env.VITE_KAPITELSHELF_API;
  return `${APIUrl}/books/${book.id}/cover`;
};

export const BookFileUrl = (book: BookDTO | undefined): string | undefined => {
  if (
    book === undefined ||
    book?.location?.type !== 1 ||
    book?.location?.fileInfo === undefined ||
    book?.location?.fileInfo === null
  ) {
    return undefined;
  }

  const APIUrl = IsMobileApp()
    ? GetMobileApiBaseUrl()
    : import.meta.env.VITE_KAPITELSHELF_API;
  return `${APIUrl}/books/${book.id}/file`;
};

export const RenameFile = (file: File, fileName: string): File =>
  new File(
    [file], // keep the same file‐contents
    fileName, // override the name
    {
      type: file.type, // preserve MIME type
      lastModified: file.lastModified, // preserve last-modified timestamp
    }
  );
