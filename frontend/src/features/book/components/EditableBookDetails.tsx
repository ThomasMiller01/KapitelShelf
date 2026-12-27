import { yupResolver } from "@hookform/resolvers/yup";

import CategoryIcon from "@mui/icons-material/Category";
import ImportContactsIcon from "@mui/icons-material/ImportContacts";
import LocalOfferIcon from "@mui/icons-material/LocalOffer";
import PersonIcon from "@mui/icons-material/Person";
import { Box, Button, Divider, Grid, Stack, TextField } from "@mui/material";
import { DateField } from "@mui/x-date-pickers/DateField";
import dayjs from "dayjs";
import type { ReactNode } from "react";
import { type ReactElement, useEffect, useState } from "react";
import { Controller, FormProvider, useForm } from "react-hook-form";

import type { MetadataDTO } from "../../../lib/api/KapitelShelf.Api/api";
import {
  type BookDTO,
  type CategoryDTO,
  type SeriesDTO,
  type TagDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import { AiButton } from "../../../shared/components/AiButton";
import { AutoComplete } from "../../../shared/components/base/AutoComplete";
import FileUploadButton from "../../../shared/components/base/FileUploadButton";
import ItemList from "../../../shared/components/base/ItemList";
import { useApi } from "../../../shared/contexts/ApiProvider";
import { useMobile } from "../../../shared/hooks/useMobile";
import { ImageTypes } from "../../../shared/utils/FileTypesUtils";
import {
  BookFileUrl,
  RenameFile,
  UrlToFile,
} from "../../../shared/utils/FileUtils";
import { AuthorNames, ParseAuthorName } from "../../authors/utils/AuthorUtils";
import EditableLocationDetails from "../../location/components/EditableLocationDetails";
import { toLocationTypeDTO } from "../../location/utils/LocationUtils";
import MetadataDialog from "../../metadata/components/MetadataDialog";
import { useAiEnabled } from "../../settings/ai/hooks/useAiEnabled";
import { useAiGenerateCategoriesTags } from "../hooks/api/useAiGenerateCategoriesTags";
import { useProxyCover } from "../hooks/api/useProxyCover";
import { useCoverImage } from "../hooks/useCoverImage";
import type { BookFormValues } from "../utils/BookSchema";
import { BookSchema } from "../utils/BookSchema";

interface ActionProps {
  name: string;
  onClick: (book: BookDTO, cover: File, bookFile?: File) => void;
  icon?: ReactNode;
}

interface EditableBookDetailsProps {
  initial?: BookDTO;
  action?: ActionProps;
}

const EditableBookDetails = ({
  initial,
  action,
}: EditableBookDetailsProps): ReactElement => {
  const { isMobile } = useMobile();
  const { clients } = useApi();

  const aiEnabled = useAiEnabled();
  const {
    mutate: aiGenerateCategoriesTags,
    isPending: aiGenerateCategoriesTagsLoading,
  } = useAiGenerateCategoriesTags();

  const methods = useForm({
    resolver: yupResolver(BookSchema),
    mode: "onBlur",
    defaultValues: {
      title: initial?.title ?? "",
      description: initial?.description ?? "",
      releaseDate: initial?.releaseDate ? dayjs(initial.releaseDate) : null,
      pageNumber: initial?.pageNumber,
      series: initial?.series?.name,
      seriesNumber: initial?.seriesNumber,
      authors: AuthorNames(initial?.authors),
      locationUrl: initial?.location?.url ?? "",
      locationType: initial?.location?.type ?? 1,
      categories:
        initial?.categories?.flatMap((x) => (x.name ? [x.name] : [])) ?? [],
      tags: initial?.tags?.flatMap((x) => (x.name ? [x.name] : [])) ?? [],
    },
  });

  const {
    control,
    handleSubmit,
    trigger: triggerValidation,
    formState: { errors, isValid },
  } = methods;

  useEffect(() => {
    const bookFileUrl = BookFileUrl(initial);
    if (bookFileUrl !== undefined) {
      UrlToFile(bookFileUrl).then((file) => {
        const renamedFile = RenameFile(
          file,
          initial?.location?.fileInfo?.fileName ?? "book",
        );
        setBookFile(renamedFile);
      });
    }

    // run validation on mount
    triggerValidation();
  }, [triggerValidation, initial]);

  const { coverImage, coverFile, updateCoverFromFile, onLoadingError } =
    useCoverImage({
      initial,
    });
  const [bookFile, setBookFile] = useState<File>();

  // stays estimated until the user sets a page number
  const [isPageNumberEstimated, setIsPageNumberEstimated] = useState(
    initial?.isPageNumberEstimated ?? false,
  );

  const onSubmit = (data: BookFormValues): void => {
    if (action === undefined || coverFile === undefined) {
      return;
    }

    const book: BookDTO = {
      title: data.title,
      description: data.description,
      releaseDate: data.releaseDate?.toISOString() ?? undefined,
      pageNumber: data.pageNumber ?? undefined,
      isPageNumberEstimated,
      series: data.series ? ({ name: data.series } as SeriesDTO) : undefined,
      seriesNumber: data.seriesNumber ?? undefined,
      authors: data.authors?.flatMap((x) =>
        x ? [ParseAuthorName(x, initial?.authors)] : [],
      ),
      location: {
        type: toLocationTypeDTO(data.locationType ?? -1),
        url: data.locationUrl !== "" ? data.locationUrl : undefined,
        fileInfo: initial?.location?.fileInfo, // keep initial location fileInfo, will be updated in later request
      },
      cover: initial?.cover, // keep initial cover, will be updated in later request
      categories: data.categories?.map((x): CategoryDTO => ({ name: x })),
      tags: data.tags?.map((x): TagDTO => ({ name: x })),
    };

    action.onClick(book, coverFile, bookFile);
  };

  const { mutateAsync: getProxyCover } = useProxyCover();

  // import metadata
  const [importMetadataDialogOpen, setImportMetadataDialogOpen] =
    useState(false);
  const handleImportMetadata = (metadata: MetadataDTO): void => {
    setImportMetadataDialogOpen(false);

    let authors = methods.getValues("authors");
    const { authors: importedAuthors } = metadata;
    if (importedAuthors && importedAuthors.length > 0) {
      // an author can only be added once
      authors = [...new Set(importedAuthors.map((x) => x.trim()))].filter(
        (x) => x.length > 0,
      );
    }

    let categories = methods.getValues("categories");
    const { categories: importedCategories } = metadata;
    if (importedCategories && importedCategories.length > 0) {
      categories = importedCategories;
    }

    let tags = methods.getValues("tags");
    const { tags: importedTags } = metadata;
    if (importedTags && importedTags.length > 0) {
      tags = importedTags;
    }

    if (metadata.pages !== undefined && metadata.pages !== null) {
      setIsPageNumberEstimated(false);
    }

    // update the form values with the imported metadata
    methods.reset({
      title: metadata.title ?? methods.getValues("title"),
      description: metadata.description ?? methods.getValues("description"),
      authors,
      releaseDate: metadata.releaseDate
        ? dayjs(metadata.releaseDate)
        : methods.getValues("releaseDate"),
      pageNumber: metadata.pages ?? methods.getValues("pageNumber"),
      categories,
      tags,
      series: metadata.series ?? methods.getValues("series"),
      seriesNumber: metadata.volume ?? methods.getValues("seriesNumber"),
      locationType: methods.getValues("locationType"),
      locationUrl: methods.getValues("locationUrl"),
    });

    // cover
    if (metadata.coverUrl) {
      // use proxy-cover endpoint to prevent CORS issues from google
      getProxyCover(metadata.coverUrl).then((response) => {
        updateCoverFromFile(response.data);
      });
    } else {
      // no cover is set, leave current cover
    }
  };

  return (
    <Box margin="15px">
      <FormProvider {...methods}>
        <form onSubmit={handleSubmit(onSubmit)}>
          <Grid container spacing={{ xs: 1, md: 4 }} columns={11}>
            <Grid size={{ xs: 0, md: 1 }}></Grid>

            <Grid size={{ xs: 11, md: 2.5 }}>
              <Stack spacing={1} alignItems="center">
                <img
                  src={coverImage}
                  onError={onLoadingError}
                  style={{
                    width: "100%",
                    borderRadius: 2,
                    boxShadow: "3",
                    marginLeft: isMobile ? "auto" : 0,
                    marginRight: isMobile ? "auto" : 0,
                  }}
                />

                <FileUploadButton
                  onFileChange={updateCoverFromFile}
                  accept={ImageTypes}
                >
                  Upload Cover
                </FileUploadButton>
              </Stack>
            </Grid>

            <Grid size={{ xs: 11, md: 6.5 }} mt="20px">
              <Stack spacing={2} width={isMobile ? "100%" : "60%"}>
                {/* Title */}
                <Controller
                  name="title"
                  control={control}
                  render={({ field }) => (
                    <TextField
                      {...field}
                      label="Title"
                      variant="filled"
                      error={Boolean(errors.title)}
                      helperText={errors.title?.message}
                    />
                  )}
                />

                {/* Description */}
                <Controller
                  name="description"
                  control={control}
                  render={({ field }) => (
                    <TextField
                      {...field}
                      label="Description"
                      variant="filled"
                      multiline
                      minRows={4}
                    />
                  )}
                />

                <Stack
                  direction="row"
                  spacing={2}
                  justifyContent="space-between"
                >
                  {/* Page Number */}
                  <Controller
                    name="pageNumber"
                    control={control}
                    render={({ field }) => (
                      <TextField
                        {...field}
                        onChange={(event) => {
                          setIsPageNumberEstimated(false);
                          field.onChange(event);
                        }}
                        label="Page Number"
                        variant="filled"
                        type="number"
                        error={Boolean(errors.pageNumber)}
                        helperText={errors.pageNumber?.message}
                      />
                    )}
                  />

                  {/* Release Date */}
                  <Controller
                    name="releaseDate"
                    control={control}
                    render={({ field }) => (
                      <DateField
                        {...field}
                        label="Release Date"
                        variant="filled"
                        error={Boolean(errors.releaseDate)}
                      />
                    )}
                  />
                </Stack>

                {/* Authors, the first one is the main author */}
                <Stack direction="row" spacing={1} alignItems="start">
                  <PersonIcon
                    sx={{ mr: "5px !important", mt: "3px !important" }}
                  />
                  <Controller
                    name="authors"
                    control={control}
                    render={({ field }) => (
                      <ItemList
                        itemName="Author"
                        items={field.value?.map((x) => x ?? "")}
                        variant="filled"
                        square
                        onChange={field.onChange}
                        reorderable
                        useAutocomplete
                        autocompleteFetchSuggestions={async (x) => {
                          const { data } =
                            await clients.authors.authorsAutocompleteGet(x);
                          return data;
                        }}
                      />
                    )}
                  />
                </Stack>

                <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
                  {/* Series */}
                  <Controller
                    name="series"
                    control={control}
                    render={({ field }) => (
                      <AutoComplete
                        {...field}
                        label="Series"
                        variant="filled"
                        fullWidth
                        error={Boolean(errors.series)}
                        helperText={errors.series?.message}
                        fetchSuggestions={async (value) => {
                          const { data } =
                            await clients.series.seriesAutocompleteGet(value);
                          return data;
                        }}
                      />
                    )}
                  />

                  {/* Volume */}
                  <Controller
                    name="seriesNumber"
                    control={control}
                    render={({ field }) => (
                      <TextField
                        {...field}
                        label="Volume"
                        variant="filled"
                        type="number"
                        error={Boolean(errors.seriesNumber)}
                        helperText={errors.seriesNumber?.message}
                      />
                    )}
                  />
                </Stack>

                {/* Location */}
                <EditableLocationDetails
                  initial={initial}
                  control={control}
                  onFileChange={setBookFile}
                />

                {/* Categories */}
                <Stack direction="row" spacing={1} alignItems="start">
                  <CategoryIcon sx={{ mr: "5px !important" }} />
                  <Controller
                    name="categories"
                    control={control}
                    render={({ field }) => (
                      <ItemList
                        itemName="Category"
                        items={field.value?.map((x) => x ?? "")}
                        onChange={field.onChange}
                        useAutocomplete
                        autocompleteFetchSuggestions={async (x) => {
                          const { data } =
                            await clients.books.booksAutocompleteCategoryGet(x);
                          return data;
                        }}
                      />
                    )}
                  />
                </Stack>

                {/* Tags */}
                <Stack direction="row" spacing={1} alignItems="start">
                  <LocalOfferIcon sx={{ mr: "5px !important" }} />
                  <Controller
                    name="tags"
                    control={control}
                    render={({ field }) => (
                      <ItemList
                        itemName="Tag"
                        items={field.value?.map((x) => x ?? "")}
                        onChange={field.onChange}
                        variant="outlined"
                        useAutocomplete
                        autocompleteFetchSuggestions={async (x) => {
                          const { data } =
                            await clients.books.booksAutocompleteTagGet(x);
                          return data;
                        }}
                      />
                    )}
                  />
                </Stack>

                {aiEnabled && (
                  <Box width="100%" textAlign="right" mt="5px !important">
                    <AiButton
                      tooltip="Automatically generate tags and categories using AI"
                      onClick={() => {
                        aiGenerateCategoriesTags(initial?.id, {
                          onSuccess: (data) => {
                            if (!data) {
                              return;
                            }

                            const normalize = (
                              values: (string | undefined)[] | undefined,
                            ): string[] =>
                              (values ?? []).filter(
                                (x): x is string => typeof x === "string",
                              );

                            const currentCategories = normalize(
                              methods.getValues("categories"),
                            );
                            const currentTags = normalize(
                              methods.getValues("tags"),
                            );

                            methods.setValue(
                              "categories",
                              mergeUniqueItemsInList(
                                currentCategories,
                                data.categories ?? [],
                              ),
                              { shouldDirty: true, shouldValidate: true },
                            );

                            methods.setValue(
                              "tags",
                              mergeUniqueItemsInList(
                                currentTags,
                                data.tags ?? [],
                              ),
                              { shouldDirty: true, shouldValidate: true },
                            );
                          },
                        });
                      }}
                      loading={aiGenerateCategoriesTagsLoading}
                      loadingPosition="start"
                    >
                      Generate Tags & Categories
                    </AiButton>
                  </Box>
                )}

                <Divider />

                <Stack
                  direction={{ xs: "column", md: "row" }}
                  spacing={2}
                  justifyContent="space-between"
                  alignItems="end"
                  mt="15px"
                >
                  <Button
                    variant="outlined"
                    startIcon={<ImportContactsIcon />}
                    sx={{
                      alignItems: "start",
                      width: "fit-content",
                      height: "fit-content",
                      whiteSpace: "nowrap",
                    }}
                    onClick={() => setImportMetadataDialogOpen(true)}
                  >
                    Import Metadata
                  </Button>
                  {action && (
                    <Button
                      variant="contained"
                      startIcon={action.icon}
                      type="submit"
                      disabled={!isValid}
                      sx={{
                        alignItems: "start",
                        width: "fit-content",
                        height: "fit-content",
                        whiteSpace: "nowrap",
                      }}
                    >
                      {action.name}
                    </Button>
                  )}
                </Stack>
              </Stack>
            </Grid>
          </Grid>

          {/* Metadata Import Dialog */}
          <Controller
            name="title"
            control={control}
            render={({ field }) => (
              <MetadataDialog
                title={field.value}
                open={importMetadataDialogOpen}
                onCancel={() => setImportMetadataDialogOpen(false)}
                onConfirm={handleImportMetadata}
              />
            )}
          />
        </form>
      </FormProvider>
    </Box>
  );
};

export default EditableBookDetails;

const mergeUniqueItemsInList = (
  current: string[],
  incoming: string[],
): string[] => {
  const set = new Set(
    (current ?? []).map((x) => x?.trim() ?? "").filter((x) => x.length > 0),
  );

  for (const x of incoming ?? []) {
    const v = x?.trim() ?? "";
    if (v.length > 0) {
      set.add(v);
    }
  }

  return Array.from(set).sort((a, b) => a.localeCompare(b));
};
