import type { Palette, ThemeVars } from "@mui/material/styles";

export const ReaderContentStyles = (palette: Palette | ThemeVars["palette"]) => ({
  "& p": {
    margin: "0 0 0.5em",
    textAlign: "justify",
    textAlignLast: "left",
  },
  "& :is(h1, h2, h3, h4, h5, h6)": {
    margin: "0 0 0.5em",
    lineHeight: 1.2,
    breakAfter: "avoid",
  },
  "& :is(img, figure, pre)": {
    maxWidth: "100%",
    breakInside: "avoid",
  },
  "& img": {
    maxHeight: "min(60dvh, 30rem)",
    objectFit: "contain",
  },
  "& a": {
    color: palette.primary.main,
    textDecoration: "underline",
  },
  "& :is(pre, .reader-plain-text)": {
    whiteSpace: "pre-wrap",
  },
  "& blockquote": {
    borderLeft: "4px solid " + palette.divider,
    paddingLeft: "1em",
    marginLeft: 0,
    color: palette.text.secondary,
    fontStyle: "italic",
  },
  "& :is(ul, ol)": {
    paddingLeft: "1.6em",
    marginBottom: "1em",
  },
  "& li": {
    marginBottom: "0.4em",
  },
  "& pre": {
    padding: 12,
    borderRadius: 6,
    backgroundColor: palette.background.paper,
  },
  "& code": {
    padding: "2px 4px",
    borderRadius: 4,
    backgroundColor: palette.action.hover,
  },
  "& hr": {
    border: 0,
    borderTop: "1px solid " + palette.divider,
    margin: "2em 0",
  },
});
