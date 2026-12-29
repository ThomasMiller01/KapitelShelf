import type { ReactElement } from "react";
import { useNavigate, useParams } from "react-router-dom";

import {
  CloudStorageDetails,
  useOneDriveStartOAuthFlow,
  useStorageById,
} from "../../features/cloudstorage";
import LoadingCard from "../../shared/components/base/feedback/LoadingCard";
import { RequestErrorCard } from "../../shared/components/base/feedback/RequestErrorCard";

const CLOUD_STORAGES_URL = "/settings/cloudstorages";

export const CloudStorageDetailPage = (): ReactElement => {
  const { storageId } = useParams<{ storageId: string }>();
  const navigate = useNavigate();

  const {
    data: cloudstorage,
    isLoading,
    isError,
    refetch,
  } = useStorageById(storageId);

  const { mutate: startOAuthFlow } = useOneDriveStartOAuthFlow();

  if (isLoading) {
    return <LoadingCard useImage delayed itemName="Cloud Storage" />;
  }

  if (isError || !cloudstorage?.id) {
    return (
      <RequestErrorCard
        useImage
        itemName="cloud storage"
        onRetry={refetch}
        secondAction={() => navigate(CLOUD_STORAGES_URL)}
        secondActionText="Go to cloud storages"
      />
    );
  }

  return (
    <CloudStorageDetails
      cloudstorage={cloudstorage}
      startOAuthFlow={startOAuthFlow}
      update={refetch}
      onDeleted={() => navigate(CLOUD_STORAGES_URL, { replace: true })}
    />
  );
};
