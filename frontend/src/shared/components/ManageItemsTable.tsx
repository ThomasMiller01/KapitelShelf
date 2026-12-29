import CancelIcon from "@mui/icons-material/Cancel";
import DeleteIcon from "@mui/icons-material/Delete";
import LaunchIcon from "@mui/icons-material/Launch";
import SearchIcon from "@mui/icons-material/Search";
import ViewColumnIcon from "@mui/icons-material/ViewColumn";
import {
  Box,
  Button,
  IconButton,
  Stack,
  styled,
  TextField,
} from "@mui/material";
import InputAdornment from "@mui/material/InputAdornment";
import {
  ColumnsPanelTrigger,
  DataGrid,
  GRID_CHECKBOX_SELECTION_COL_DEF,
  GridColDef,
  GridRenderCellParams,
  GridToolbarProps,
  GridTreeNodeWithRender,
  QuickFilter,
  QuickFilterClear,
  QuickFilterControl,
  Toolbar,
  ToolbarButton,
} from "@mui/x-data-grid";
import { DatePicker } from "@mui/x-date-pickers/DatePicker";
import dayjs, { Dayjs } from "dayjs";
import { ReactNode, useMemo, useState } from "react";
import { NavLink } from "react-router-dom";
import {
  setItemsTableParamsProps,
  SortingModel,
} from "../hooks/useItemsTableParams";
import { useSetting } from "../hooks/useSetting";
import { toTitleCase } from "../utils/TextUtils";
import { IconButtonWithTooltip } from "./base/IconButtonWithTooltip";
import ConfirmDialog from "./base/feedback/ConfirmDialog";

declare module "@mui/x-data-grid" {
  interface ToolbarPropsOverrides {
    selected: string[];
    itemName?: string;
    deleteAction?: (selectedItemIds: string[]) => void;
    deleteDescription?: string;
    additionalActions?: AdditionalAction[];
  }
}

const StyledQuickFilter = styled(QuickFilter)({
  marginLeft: "auto",
});

export interface AdditionalAction {
  label: string;
  icon?: ReactNode;
  action: (selectedItemIds: string[]) => void;
  disabled?: (selectedItemIds: string[]) => boolean;
}

interface Actions {
  deleteAction?: (selectedItemIds: string[]) => void;
  deleteDescription?: string;
  additionalActions?: AdditionalAction[];
}

interface ManageItemsTableProps extends Actions {
  settingKey: string;

  // data
  items: any[];
  isLoading: boolean;
  totalItems?: number;

  // all items are already loaded, so page, sort and filter them here, without a selection
  clientSide?: boolean;

  // layout
  columns: GridColDef<any>[];
  itemName?: string;
  highlightedItemId?: string;

  // pagination & sorting
  page?: number;
  pageSize?: number;
  sorting?: SortingModel;
  filter?: string | null;
  setItemsTableParams?: (params: setItemsTableParamsProps) => void;

  // editing
  onRowEdit?: (updatedRow: any, originalRow: any) => void;
}

export const ManageItemsTable: React.FC<ManageItemsTableProps> = ({
  settingKey,

  // data
  items,
  isLoading,
  totalItems,
  clientSide = false,

  // layout
  columns: baseColumns,
  itemName,
  highlightedItemId,

  // pagination & sorting
  page = 1,
  pageSize = 15,
  sorting,
  filter,
  setItemsTableParams,

  // actions
  deleteAction,
  deleteDescription,
  additionalActions,

  // editing
  onRowEdit,
}) => {
  const columns = useMemo(
    () =>
      clientSide
        ? baseColumns
        : [
            {
              ...GRID_CHECKBOX_SELECTION_COL_DEF,
              hideable: true,
            },
            ...baseColumns,
          ],
    [baseColumns, clientSide],
  );

  const [visibleColumns, setVisibleColumns] = useSetting(
    `${settingKey}-columns`,
    columns.map((x) => x.field),
  );

  const [selected, setSelected] = useState<string[]>([]);

  const paginationModel = useMemo(
    () => ({
      page: page - 1,
      pageSize,
    }),
    [page, pageSize],
  );

  const sortModel = useMemo(
    () =>
      sorting && sorting.field && sorting.sort
        ? [{ field: sorting.field, sort: sorting.sort }]
        : [],
    [sorting?.field, sorting?.sort],
  );

  const filterModel = useMemo(
    () => ({
      items: [],
      quickFilterValues: filter ? filter.split(" ") : [],
    }),
    [filter],
  );

  return (
    <Box>
      <DataGrid
        // data
        rows={items}
        columns={columns}
        rowCount={clientSide ? undefined : (totalItems ?? 0)}
        loading={isLoading}
        // styling
        density="compact"
        getRowClassName={({ id }) =>
          highlightedItemId !== undefined && id === highlightedItemId
            ? "highlighted-row"
            : ""
        }
        // columns visibility
        columnVisibilityModel={Object.fromEntries(
          columns.map((column) => [
            column.field,
            visibleColumns.includes(column.field),
          ]),
        )}
        disableRowSelectionExcludeModel
        onColumnVisibilityModelChange={(visibilityModel) => {
          const allFields = columns.map((c) => c.field);

          const newVisibleColumns =
            Object.keys(visibilityModel).length === 0
              ? allFields
              : allFields.filter((field) => visibilityModel[field] !== false);

          setVisibleColumns(newVisibleColumns);
        }}
        // selection
        checkboxSelection={!clientSide}
        onRowSelectionModelChange={(newRowSelectionModel) =>
          setSelected(
            Array.from(newRowSelectionModel.ids).map((x) => String(x)),
          )
        }
        disableRowSelectionOnClick
        // pagination
        paginationMode={clientSide ? "client" : "server"}
        initialState={{ pagination: { paginationModel } }}
        pageSizeOptions={[15, 25, 50]}
        paginationModel={clientSide ? undefined : paginationModel}
        onPaginationModelChange={(model) =>
          setItemsTableParams?.({
            nextPage: model.page + 1,
            nextPageSize: model.pageSize,
          })
        }
        // sorting
        disableColumnSorting={!sorting && !clientSide}
        sortingMode={clientSide ? "client" : "server"}
        sortModel={clientSide ? undefined : sortModel}
        onSortModelChange={(sortingModel) => {
          const first = sortingModel[0];

          setItemsTableParams?.({
            nextSorting: {
              field: first?.field ?? null,
              sort:
                first?.sort === "asc" || first?.sort === "desc"
                  ? first.sort
                  : null,
            },

            // reset pagination when trying to sort
            nextPage: 1,
          });
        }}
        // filter
        disableColumnFilter
        filterMode={clientSide ? "client" : "server"}
        filterModel={clientSide ? undefined : filterModel}
        onFilterModelChange={(model, _) =>
          setItemsTableParams?.({
            nextFilter: model.quickFilterValues?.join(" "),

            // reset pagination when trying to filter
            nextPage: 1,
          })
        }
        // editing
        editMode="row"
        processRowUpdate={(updatedRow, originalRow) => {
          onRowEdit?.(updatedRow, originalRow);
          return updatedRow;
        }}
        // language
        localeText={{
          noRowsLabel: `No ${itemName ?? "row"}s`,
          noResultsOverlayLabel: `No ${itemName ?? "result"}s found`,
          footerRowSelected: (count) =>
            count !== 1
              ? `${count.toLocaleString()} ${itemName ?? "row"}s selected`
              : `${count.toLocaleString()} ${itemName ?? "row"} selected`,
          footerTotalRows: `Total ${toTitleCase(itemName) ?? "Row"}s:`,
          checkboxSelectionSelectAllRows: `Select all ${itemName ?? "row"}s`,
          checkboxSelectionUnselectAllRows: `Unselect all ${
            itemName ?? "row"
          }s`,
          checkboxSelectionSelectRow: `Select ${itemName ?? "row"}`,
          checkboxSelectionUnselectRow: `Unselect ${itemName ?? "row"}`,
          paginationRowsPerPage: `${toTitleCase(itemName) ?? "Row"}s per page`,
        }}
        // Toolbar
        slots={{ toolbar: ManageItemsToolbar }}
        showToolbar
        slotProps={{
          toolbar: {
            selected,
            itemName,
            deleteAction,
            deleteDescription,
            additionalActions,
            showQuickFilter: clientSide || filter !== undefined,
          },
        }}
        // Styling
        sx={{
          "& .highlighted-row, & .highlighted-row:hover": {
            backgroundColor: "action.selected",
          },
          "& .MuiDataGrid-cell--editing": {
            border: "1px solid",
            borderColor: (theme) =>
              `${theme.palette.secondary.main} !important`,
          },
          "& .MuiDataGrid-cell:focus-within": {
            outline: "none !important",
          },
        }}
      />
    </Box>
  );
};

interface ManageItemsToolbarProps extends GridToolbarProps, Actions {
  selected: string[];
  itemName?: string;
}

const ManageItemsToolbar: React.FC<ManageItemsToolbarProps> = ({
  selected,
  itemName,
  deleteAction,
  deleteDescription,
  additionalActions,
  showQuickFilter,
}) => {
  const [deleteDialogOpen, setDeleteDialogOpen] = useState(false);

  return (
    <Toolbar style={{ minHeight: "auto" }}>
      <Stack
        direction={{ xs: "column", md: "row" }}
        spacing={{ xs: 1.5, md: 1 }}
        justifyContent="space-between"
        alignItems="start"
        sx={{ width: "100%" }}
      >
        <Stack direction="row" spacing={{ xs: 1, md: 2 }} alignItems="center">
          {/* Columns */}
          <ColumnsPanelTrigger render={<ToolbarButton />}>
            <ViewColumnIcon fontSize="small" />
          </ColumnsPanelTrigger>

          {/* Filter */}
          {showQuickFilter && (
            <StyledQuickFilter expanded debounceMs={400}>
              <QuickFilterControl
                render={({ ref, ...other }) => (
                  <TextField
                    {...other}
                    sx={{ width: 240 }}
                    inputRef={ref}
                    placeholder="Search..."
                    variant="standard"
                    slotProps={{
                      input: {
                        startAdornment: (
                          <InputAdornment position="start">
                            <SearchIcon fontSize="small" />
                          </InputAdornment>
                        ),
                        endAdornment: other.value ? (
                          <InputAdornment position="end">
                            <QuickFilterClear
                              edge="end"
                              size="small"
                              material={{ sx: { marginRight: -0.75 } }}
                            >
                              <CancelIcon fontSize="small" />
                            </QuickFilterClear>
                          </InputAdornment>
                        ) : null,
                        ...other.slotProps?.input,
                      },
                      ...other.slotProps,
                    }}
                  />
                )}
              />
            </StyledQuickFilter>
          )}
        </Stack>

        <Stack
          direction="row"
          gap={1}
          flexWrap="wrap"
          alignItems="center"
          justifyContent="end"
          sx={{ width: "100%" }}
        >
          {additionalActions?.map(({ label, action, icon, disabled }) => {
            const isDisabled = disabled?.(selected);
            return (
              <Button
                key={label}
                size="small"
                variant="contained"
                color="secondary"
                startIcon={icon}
                disabled={isDisabled}
                onClick={() => action(selected)}
              >
                {label}
              </Button>
            );
          })}

          {/* Delete */}
          {deleteAction && (
            <>
              <IconButtonWithTooltip
                tooltip={`Delete ${selected.length} selected ${
                  itemName ?? "row"
                }${selected.length > 1 ? "s" : ""}`}
                disabled={selected.length === 0}
                color="error"
                onClick={() => setDeleteDialogOpen(true)}
              >
                <DeleteIcon />
              </IconButtonWithTooltip>
              <ConfirmDialog
                open={deleteDialogOpen}
                description={deleteDescription}
                onCancel={() => setDeleteDialogOpen(false)}
                onConfirm={() => {
                  deleteAction(selected);
                  setDeleteDialogOpen(false);
                }}
              />
            </>
          )}
        </Stack>
      </Stack>
    </Toolbar>
  );
};

export const LinkColumn = (
  to: (params: GridRenderCellParams) => string,
): GridColDef<any> => {
  return {
    field: "Link",
    headerName: "",
    width: 64,
    sortable: false,
    filterable: false,
    disableColumnMenu: true,
    align: "center",
    renderCell: (params) => {
      const toValue = to(params);
      return (
        <IconButton
          component={NavLink}
          to={toValue}
          size="small"
          color="inherit"
        >
          <LaunchIcon fontSize="small" />
        </IconButton>
      );
    },
  };
};

export const EditDatePickerCell = ({
  id,
  field,
  value,
  api,
}: GridRenderCellParams<any, any, any, GridTreeNodeWithRender>) => {
  const current: Dayjs | null = value instanceof Date ? dayjs(value) : null;

  return (
    <DatePicker
      value={current}
      onChange={(next: Dayjs | null) => {
        api.setEditCellValue(
          {
            id,
            field,
            value: next
              ? new Date(Date.UTC(next.year(), next.month(), next.date()))
              : null,
          },
          { debounceMs: 0 },
        );
      }}
      slotProps={{
        textField: {
          variant: "standard",
          size: "small",
          fullWidth: true,
          sx: {
            "& .MuiPickersInputBase-root::before": {
              borderBottom: "none !important",
            },
            "& .MuiPickersInputBase-root:hover::before": {
              borderBottom: "none !important",
            },
            "& .MuiPickersInputBase-root::after": {
              borderBottom: "none !important",
            },
            "& .MuiPickersInputBase-root:hover::after": {
              borderBottom: "none !important",
            },
            "& .MuiPickersSectionList-root": {
              font: "var(--DataGrid-t-typography-font-body) !important",
              pb: 0,
            },
            "& .MuiIconButton-root": {
              padding: "5px",
            },
            "& .MuiSvgIcon-root": {
              fontSize: "1.2rem",
            },
            "& .MuiInputAdornment-root": {
              margin: 0,
            },
          },
        },
      }}
    />
  );
};

export const EditAutoCompleteSX = {
  display: "flex",
  alignItems: "center",
  width: "95%",
  margin: "0 auto",
  "& .MuiInputBase-root::before": {
    borderBottom: "none !important",
  },
  "& .MuiInputBase-root:hover::before": {
    borderBottom: "none !important",
  },
  "& .MuiInputBase-root::after": {
    borderBottom: "none !important",
  },
  "& .MuiInputBase-root:hover::after": {
    borderBottom: "none !important",
  },
  "& .MuiInputBase-input": {
    font: "var(--DataGrid-t-typography-font-body) !important",
    pb: "0 !important",
  },
};
