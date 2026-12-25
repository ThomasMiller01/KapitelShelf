import { Box, Stack, Typography } from "@mui/material";
import type { GridColDef } from "@mui/x-data-grid";
import { type ComponentProps, type ReactElement, useMemo } from "react";

import type { AccountDTO } from "../../../lib/api/KapitelShelf.Api/api";
import { ManageItemsTable } from "../../../shared/components/ManageItemsTable";
import { useAuth } from "../../../shared/hooks/useAuth";
import { useMobile } from "../../../shared/hooks/useMobile";
import { AccountRole, AccountStatus } from "../utils/AccountUtils";
import { type AccountAction, AccountActions } from "./AccountActions";
import { AccountStatusLabel } from "./AccountStatusLabel";
import { RoleLabel } from "./RoleLabel";

interface AccountsTableProps {
  title: string;
  accounts: AccountDTO[];
  // the external provider, or undefined for local accounts
  provider?: string;
  onAction: (action: AccountAction, account: AccountDTO) => void;
  toolbarActions?: ComponentProps<typeof ManageItemsTable>["additionalActions"];
}

export const AccountsTable = ({
  title,
  accounts,
  provider,
  onAction,
  toolbarActions,
}: AccountsTableProps): ReactElement => {
  const { account: ownAccount } = useAuth();
  const ownId = ownAccount?.id;
  const { isMobile } = useMobile();

  // the columns differ, so their visibility is saved separately
  const settingKey = [
    isMobile ? "manage-accounts-mobile" : "manage-accounts",
    provider,
  ]
    .filter(Boolean)
    .join("-");

  const columns = useMemo<GridColDef<AccountDTO>[]>(
    () => [
      {
        field: "username",
        headerName: "Username",
        minWidth: isMobile ? 120 : 200,
        flex: 1,
        valueGetter: (_, row) =>
          row.id === ownId ? `${row.username} (you)` : row.username,
        // the status has no own column on mobile
        renderCell: isMobile
          ? ({ row, value }) => (
              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                height="100%"
              >
                <AccountStatusLabel account={row} dotOnly />
                <Typography variant="inherit" noWrap>
                  {value}
                </Typography>
              </Stack>
            )
          : undefined,
      },
      {
        field: "role",
        headerName: "Role",
        width: isMobile ? 52 : 150,
        disableColumnMenu: isMobile,
        valueGetter: (_, row) => AccountRole(row).label,
        renderCell: ({ row }) => (
          <Stack height="100%" justifyContent="center">
            <RoleLabel {...AccountRole(row)} iconOnly={isMobile} />
          </Stack>
        ),
      },
      ...(isMobile
        ? []
        : ([
            {
              field: "status",
              headerName: "Status",
              width: 190,
              valueGetter: (_, row) => AccountStatus(row).label,
              renderCell: ({ row }) => <AccountStatusLabel account={row} />,
            },
          ] satisfies GridColDef<AccountDTO>[])),
      {
        field: "actions",
        headerName: "",
        width: isMobile ? 145 : 190,
        sortable: false,
        hideable: false,
        disableColumnMenu: true,
        align: "right",
        renderCell: ({ row }) => (
          <AccountActions
            account={row}
            isOwn={row.id === ownId}
            onAction={(action) => onAction(action, row)}
          />
        ),
      },
    ],
    [ownId, isMobile, onAction]
  );

  return (
    <Box component="section" aria-label={`${title} accounts`}>
      <Typography variant="h6" gutterBottom>
        {title}
      </Typography>
      <ManageItemsTable
        key={settingKey}
        settingKey={settingKey}
        items={accounts}
        isLoading={false}
        clientSide
        columns={columns}
        itemName="account"
        highlightedItemId={ownId}
        additionalActions={toolbarActions}
      />
    </Box>
  );
};
