import PersonAddAlt1Icon from "@mui/icons-material/PersonAddAlt1";
import { Stack } from "@mui/material";
import { type ReactElement, useCallback, useMemo, useState } from "react";

import type { AccountDTO } from "../../../lib/api/KapitelShelf.Api/api";
import LoadingCard from "../../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../../shared/components/base/feedback/RequestErrorCard";
import { useAuth } from "../../../shared/hooks/useAuth";
import { useLoginProviders } from "../../auth/hooks/useLoginProviders";
import { useAccountsList } from "../hooks/api/useAccountsList";
import type { AccountAction } from "./AccountActions";
import { AccountsTable } from "./AccountsTable";
import { ApproveAccountDialog } from "./dialogs/ApproveAccountDialog";
import { CreateAccountDialog } from "./dialogs/CreateAccountDialog";
import { DeleteAccountDialog } from "./dialogs/DeleteAccountDialog";
import { DisableAccountDialog } from "./dialogs/DisableAccountDialog";
import { EditAccountDialog } from "./dialogs/EditAccountDialog";
import { ResetPasswordDialog } from "./dialogs/ResetPasswordDialog";

type OpenDialog =
  | { type: "create" }
  | { type: AccountAction; account: AccountDTO };

export const ManageAccountsList = (): ReactElement => {
  const { account: ownAccount } = useAuth();
  const { data: accounts, isLoading, isError, refetch } = useAccountsList();
  const { data: providers } = useLoginProviders();

  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const onClose = (): void => setDialog(null);
  const onAction = useCallback(
    (type: AccountAction, account: AccountDTO): void =>
      setDialog({ type, account }),
    []
  );

  // one list for each provider, also for removed ones that still have accounts
  const externalLists = useMemo(() => {
    const names = new Map<string, string>();
    providers?.forEach((x) => names.set(x.name ?? "", x.displayName ?? ""));
    accounts?.forEach(({ provider }) => {
      if (provider && !names.has(provider)) {
        names.set(provider, provider);
      }
    });
    return Array.from(names, ([name, title]) => ({ name, title }));
  }, [accounts, providers]);

  if (isLoading) {
    return <LoadingCard delayed itemName="Accounts" />;
  }

  if (isError) {
    return <RequestErrorCard itemName="Accounts" onRetry={refetch} />;
  }

  return (
    <Stack spacing={4}>
      <AccountsTable
        title="KapitelShelf"
        accounts={accounts?.filter((x) => !x.provider) ?? []}
        onAction={onAction}
        toolbarActions={[
          {
            label: "Create account",
            icon: <PersonAddAlt1Icon />,
            action: () => setDialog({ type: "create" }),
          },
        ]}
      />
      {externalLists.map(({ name, title }) => (
        <AccountsTable
          key={name}
          title={title}
          provider={name}
          accounts={accounts?.filter((x) => x.provider === name) ?? []}
          onAction={onAction}
        />
      ))}

      {dialog?.type === "create" && <CreateAccountDialog onClose={onClose} />}
      {dialog?.type === "approve" && (
        <ApproveAccountDialog account={dialog.account} onClose={onClose} />
      )}
      {dialog?.type === "edit" && (
        <EditAccountDialog
          account={dialog.account}
          isOwn={dialog.account.id === ownAccount?.id}
          onClose={onClose}
        />
      )}
      {dialog?.type === "password" && (
        <ResetPasswordDialog account={dialog.account} onClose={onClose} />
      )}
      {dialog?.type === "disable" && (
        <DisableAccountDialog account={dialog.account} onClose={onClose} />
      )}
      {dialog?.type === "delete" && (
        <DeleteAccountDialog account={dialog.account} onClose={onClose} />
      )}
    </Stack>
  );
};
