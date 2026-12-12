import { Box, Stack, Typography } from "@mui/material";
import { styled } from "@mui/material/styles";
import { type ReactElement, useState } from "react";

import { DRAWER_WIDTH } from "../../../shared/components/base/ResponsiveDrawer";
import {
  IsMobileApp,
  MOBILE_APP_BOTTOM_INSET,
} from "../../../shared/utils/MobileUtils";
import { useReaderBattery } from "../hooks/device/useReaderBattery";
import { useReaderClock } from "../hooks/device/useReaderClock";
import { useReaderOrientation } from "../hooks/device/useReaderOrientation";
import { useReaderCompactLayout } from "../hooks/useReaderCompactLayout";
import { useReaderPageControls } from "../hooks/useReaderPageControls";
import { useReaderPagination } from "../hooks/useReaderPagination";
import type { BookLocation, ReadingDocument } from "../utils/Document";
import { READING_COLUMN_GAP } from "../utils/SectionPagination";
import { BatteryStatus } from "./BatteryStatus";
import { BottomControls } from "./BottomControls";
import { PaginationButton } from "./PaginationButton";
import { Sidebar } from "./Sidebar";
import { useReaderTheme } from "./ThemeProvider";
import { Toolbar } from "./Toolbar";

const ContentWrapper = styled("div", {
  shouldForwardProp: (prop) => prop !== "open" && prop !== "compact",
})<{ open: boolean; compact: boolean }>(({ theme, open, compact }) => ({
  display: "flex",
  flexGrow: 1,
  minWidth: 0,
  width: "100%",
  height: IsMobileApp()
    ? "calc(100dvh - " + MOBILE_APP_BOTTOM_INSET + ")"
    : "100dvh",
  transition: theme.transitions.create("margin", {
    easing: theme.transitions.easing.sharp,
    duration: theme.transitions.duration.leavingScreen,
  }),
  marginLeft: compact || open ? 0 : -DRAWER_WIDTH,
}));

const ReaderPage = styled(Box, {
  shouldForwardProp: (prop) => prop !== "compact",
})<{ compact: boolean }>(({ theme, compact }) => ({
  position: "relative",
  width: "100%",
  flex: 1,
  minHeight: 0,
  overflow: "hidden",
  backgroundColor: (theme.vars ?? theme).palette.background.paper,
  borderRadius: theme.shape.borderRadius,
  padding: theme.spacing(compact ? 1 : 2, 3),
  marginTop: "5px !important",
  touchAction: "pan-y",
  "&:focus": {
    outline: "none",
  },
}));

const ReadingSurface = styled("div")({
  position: "relative",
  height: "100%",
  overflow: "hidden",
});

const ReadingOverlay = styled("div")({
  position: "absolute",
  inset: 0,
  overflow: "hidden",
  pointerEvents: "none",
});

const ReadingViewport = styled("div")({
  height: "100%",
  overflow: "hidden",
  touchAction: "pan-y pinch-zoom",
});

const ReadingColumns = styled("div")(({ theme }) => {
  const { palette } = theme.vars ?? theme;
  return {
    boxSizing: "border-box",
    width: "100%",
    height: "100%",
    columnCount: 1,
    columnGap: READING_COLUMN_GAP,
    columnFill: "auto",
    lineHeight: 1.7,
    overflowWrap: "anywhere",
    color: palette.text.primary,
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
  };
});

interface ReadingViewProps {
  title: string;
  subtitle?: string;
  returnUrl: string;
  book: ReadingDocument;
  startAt: BookLocation;
  onSave: (location: BookLocation) => void;
}

export const ReadingView = ({
  title,
  subtitle,
  returnUrl,
  book,
  startAt,
  onSave,
}: ReadingViewProps): ReactElement => {
  const { isCompactLayout: compact } = useReaderCompactLayout();
  const { fontScale, contentFontFamily } = useReaderTheme();
  const { batteryPercent, isCharging } = useReaderBattery();
  const clock = useReaderClock();
  useReaderOrientation();

  const [compactControlsVisible, setCompactControlsVisible] = useState(false);
  const controlsVisible = !compact || compactControlsVisible;
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const pagination = useReaderPagination({
    book,
    startAt,
    fontScale,
    contentFontFamily,
    onSave,
  });
  const { swipe, onClick, onKeyDown } = useReaderPageControls(
    pagination,
    compact ? (): void => setCompactControlsVisible((visible) => !visible) : undefined,
  );
  const { canGoBack, canGoForward, pageProgress, turn } = pagination;
  const caption = { fontSize: String(0.75 * fontScale) + "rem" };

  return (
    <>
      {/* Top Bar */}
      {controlsVisible && (
        <Toolbar
          title={title}
          subtitle={subtitle}
          isCompactLayout={compact}
          sidebarOpen={sidebarOpen}
          openSidebar={() => setSidebarOpen(true)}
        />
      )}

      {/* Sidebar */}
      <Sidebar
        returnUrl={returnUrl}
        chapters={book.chapters}
        isCompactLayout={compact}
        sidebarOpen={sidebarOpen}
        closeSidebar={() => setSidebarOpen(false)}
        onTocItemSelect={pagination.openChapter}
      />

      <ContentWrapper open={sidebarOpen} compact={compact}>
        <Stack
          px={compact ? 0 : 4}
          pt={compact ? 2.5 : 4}
          pb={compact ? 1.5 : 4}
          height="100%"
          width="100%"
          justifyContent="center"
          alignItems="center"
          direction="row"
          position="relative"
          bgcolor={
            compact && !controlsVisible
              ? "background.paper"
              : "background.default"
          }
        >
          {/* Previous Page */}
          {!compact && (
            <PaginationButton
              direction="prev"
              disabled={!canGoBack}
              isCompactLayout={false}
              onClick={() => turn(-1)}
            />
          )}

          {/* Content View */}
          <Stack
            alignItems="center"
            height="100%"
            minWidth={0}
            width={
              compact ? "100%" : "min(100%, calc((100dvh - 100px) * 2 / 3))"
            }
            justifyContent="center"
            spacing={1}
            sx={{
              transform: controlsVisible ? "scale(0.78)" : "none",
              transition: "transform 0.2s ease",
            }}
          >
            {/* Top Details */}
            <Stack
              direction="row"
              justifyContent="space-between"
              alignItems="center"
              width="100%"
              px={compact ? 2.5 : 3.5}
            >
              <Typography variant="caption" color="text.secondary" sx={caption}>
                {clock}
              </Typography>
              <BatteryStatus
                batteryPercent={batteryPercent}
                isCharging={isCharging}
                fontScale={fontScale}
              />
            </Stack>

            {/* Reading Page */}
            <ReaderPage
              {...swipe()}
              compact={compact}
              role="region"
              aria-label={
                compact
                  ? "Reading page; press Enter or Space to toggle reader controls"
                  : "Reading page"
              }
              tabIndex={0}
              onClick={onClick}
              onKeyDown={onKeyDown}
            >
              {compact && (
                <>
                  <PaginationButton
                    direction="prev"
                    disabled={!canGoBack}
                    isCompactLayout
                    onClick={() => turn(-1)}
                  />
                  <PaginationButton
                    direction="next"
                    disabled={!canGoForward}
                    isCompactLayout
                    onClick={() => turn(1)}
                  />
                </>
              )}
              <ReadingSurface>
                <ReadingViewport
                  className="reading-viewport"
                  ref={pagination.viewport}
                >
                  <ReadingColumns
                    className="reading-columns"
                    ref={pagination.columns}
                    style={{
                      fontSize: String(fontScale) + "rem",
                      fontFamily: contentFontFamily,
                    }}
                    onLoadCapture={pagination.updateLayout}
                    dangerouslySetInnerHTML={{ __html: pagination.content }}
                  />
                </ReadingViewport>
                <ReadingOverlay ref={pagination.overlay} aria-hidden="true" />
              </ReadingSurface>
            </ReaderPage>

            {/* Bottom Details */}
            <Stack
              direction="row"
              spacing={2}
              justifyContent="space-between"
              width="100%"
              px={compact ? 2.5 : 3.5}
            >
              <Typography variant="caption" color="text.secondary" sx={caption}>
                Page {pageProgress.absoluteCurrentPage} of{" "}
                {pageProgress.absoluteTotalPages}
              </Typography>
              <Typography variant="caption" color="text.secondary" sx={caption}>
                {pageProgress.progressPercent}%
              </Typography>
            </Stack>
          </Stack>

          {/* Bottom Bar */}
          {controlsVisible && (
            <Box position="absolute" bottom={0} left={0} width="100%">
              <BottomControls
                pageProgress={pageProgress}
                savedPage={pagination.savedPage}
                onPreview={pagination.previewPage}
                onNavigate={pagination.navigateToPage}
                onSaved={pagination.returnToBookmark}
              />
            </Box>
          )}

          {/* Next Page */}
          {!compact && (
            <PaginationButton
              direction="next"
              disabled={!canGoForward}
              isCompactLayout={false}
              onClick={() => turn(1)}
            />
          )}
        </Stack>
      </ContentWrapper>

      {IsMobileApp() && (
        <Box
          position="absolute"
          bottom={0}
          width="100%"
          height={MOBILE_APP_BOTTOM_INSET}
          bgcolor="background.paper"
        />
      )}
    </>
  );
};
