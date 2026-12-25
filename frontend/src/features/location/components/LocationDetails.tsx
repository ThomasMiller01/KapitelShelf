import AutoStoriesIcon from "@mui/icons-material/AutoStories";
import DownloadIcon from "@mui/icons-material/Download";
import { Button, Link, Stack } from "@mui/material";
import { type ReactElement } from "react";

import { useMutation } from "@tanstack/react-query";
import { NavLink } from "react-router-dom";
import type {
  LocationDTO,
  LocationTypeDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import { DownloadMobileFile, IsMobileApp } from "../../../shared/utils/MobileUtils";
import {
  FileUrl,
  LocalTypes,
  LocationTypeToString,
  LocationUrl,
  RealWorldTypes,
  UrlTypes,
} from "../utils/LocationUtils";

const RealWorldTypeToText = (type: LocationTypeDTO | undefined): string => {
  switch (type) {
    case 0:
      return "as Physical";

    case 5:
      return "in the Library";

    default:
      return "";
  }
};

interface LocationDetailsProps {
  bookId: string | undefined;
  location: LocationDTO;
}

const LocationDetails = ({
  bookId,
  location,
}: LocationDetailsProps): ReactElement => {
  const { mutate: downloadInApp, isPending: isDownloading } = useMutation({
    mutationFn: (url: string) =>
      DownloadMobileFile(url, location.fileInfo?.fileName ?? "book"),
    meta: {
      notify: {
        enabled: true,
        operation: "Downloading to Documents",
        showSuccess: true,
      },
    },
  });

  if (RealWorldTypes.includes(location.type ?? -1)) {
    return (
      <Stack direction="row" justifyContent="center" mt="15px">
        <Button
          variant="outlined"
          startIcon={<AutoStoriesIcon />}
          disabled
          sx={{
            color: "inherit !important",
            borderColor: "inherit !important",
            backgroundColor: "inherit !important",
          }}
        >
          Available {RealWorldTypeToText(location.type)}
        </Button>
      </Stack>
    );
  } else if (LocalTypes.includes(location.type ?? -1) && location.fileInfo) {
    const fileUrl = FileUrl({
      id: bookId,
      location: {
        fileInfo: location.fileInfo,
      },
    });

    return (
      <Stack direction="row" justifyContent="center" spacing={2} mt="15px">
        <Button
          component={NavLink}
          to={`/read/${bookId}`}
          variant="outlined"
          startIcon={<AutoStoriesIcon />}
          disabled={fileUrl === undefined}
        >
          Read
        </Button>
        <Button
          variant="outlined"
          startIcon={<DownloadIcon />}
          disabled={fileUrl === undefined || isDownloading}
          {...(IsMobileApp()
            ? { onClick: () => fileUrl && downloadInApp(fileUrl) }
            : {
                component: Link,
                href: fileUrl,
                target: "_blank",
                rel: "noreferrer",
              })}
        >
          Download
        </Button>
      </Stack>
    );
  } else if (UrlTypes.includes(location.type ?? -1)) {
    return (
      <Stack direction="row" justifyContent="center" mt="15px">
        <Button
          variant="outlined"
          component={Link}
          startIcon={<AutoStoriesIcon />}
          href={LocationUrl(location)}
          target="_blank"
          rel="noreferrer"
        >
          Read on {LocationTypeToString[location.type ?? -1]}
        </Button>
      </Stack>
    );
  }

  return <></>;
};

export default LocationDetails;
