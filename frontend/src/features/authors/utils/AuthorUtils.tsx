import { AuthorDTO } from "../../../lib/api/KapitelShelf.Api/index.ts";

export const normalizeAuthor = (a: AuthorDTO) => {
  const firstName = a.firstName?.trim() ?? "";
  const lastName = a.lastName?.trim() ?? "";

  return {
    firstName,
    lastName,
  };
};

export const AuthorName = (author: AuthorDTO | null | undefined): string =>
  `${author?.firstName?.trim() ?? ""} ${author?.lastName?.trim() ?? ""}`.trim();

export const AuthorNames = (
  authors: AuthorDTO[] | null | undefined,
): string[] => (authors ?? []).map(AuthorName).filter((x) => x.length > 0);

// shorten a list of authors for places with little space, e.g. "Jane Doe +2"
export const ShortenAuthorNames = (names: string[]): string =>
  names.length > 1 ? `${names[0]} +${names.length - 1}` : names[0] ?? "";

// convert a name to an author, reusing an already known author with the same name
export const ParseAuthorName = (
  name: string,
  knownAuthors?: AuthorDTO[] | null,
): AuthorDTO => {
  const parts = name.split(" ").filter(Boolean);
  const normalizedName = parts.join(" ");

  const known = knownAuthors?.find((x) => AuthorName(x) === normalizedName);
  if (known) {
    return { firstName: known.firstName, lastName: known.lastName };
  }

  if (parts.length <= 1) {
    // no last name
    return { firstName: normalizedName, lastName: "" };
  }

  // everything except last goes into firstName
  return {
    firstName: parts.slice(0, -1).join(" "),
    lastName: parts[parts.length - 1],
  };
};
