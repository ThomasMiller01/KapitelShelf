import { createReaderTheme, type ReaderColorScheme } from "../../../styles/Theme";

// ---------- Color Schemes ----------
export const READER_COLOR_SCHEME_OPTIONS: ReaderColorScheme[] = ["light", "sepia", "dark"];
export const DEFAULT_COLOR_SCHEME: ReaderColorScheme = "light";

export const themeForScheme = {
  light: createReaderTheme("light"),
  dark: createReaderTheme("dark"),
  sepia: createReaderTheme("sepia"),
};

// ---------- Fonts ----------
export const READER_FONT_SCALE_OPTIONS = [
  0.8, 0.9, 1, 1.1, 1.2, 1.3, 1.4, 1.5, 1.6,
];
export const DEFAULT_FONT_SCALE = 1;

export type ReaderContentFont =
  | "literata"
  | "inter"
  | "ebGaramond"
  | "comicNeue";

export const DEFAULT_CONTENT_FONT: ReaderContentFont = "literata";

interface ReaderContentFontOption {
  value: ReaderContentFont;
  label: string;
  family: string;
}

export const READER_CONTENT_FONT_OPTIONS: ReaderContentFontOption[] = [
  { value: "literata", label: "Literata", family: '"Literata", serif' },
  { value: "inter", label: "Inter", family: '"Inter", sans-serif' },
  { value: "ebGaramond", label: "EB Garamond", family: '"EB Garamond", serif' },
  { value: "comicNeue", label: "Comic Neue", family: '"Comic Neue", cursive' },
];

export const READER_CONTENT_FONT_FAMILIES: Record<ReaderContentFont, string> =
  READER_CONTENT_FONT_OPTIONS.reduce(
    (acc, option) => ({ ...acc, [option.value]: option.family }),
    {} as Record<ReaderContentFont, string>,
  );
