import * as yup from "yup";

import { AccessTokenScopeDTO } from "../../../lib/api/KapitelShelf.Api/api";

export const ACCESS_TOKEN_SCOPES = [
  { value: AccessTokenScopeDTO.NUMBER_0, label: "Read-only" },
  { value: AccessTokenScopeDTO.NUMBER_1, label: "Read and write" },
];

export const AccessTokenScopeLabel = (scope?: AccessTokenScopeDTO): string =>
  ACCESS_TOKEN_SCOPES.find((x) => x.value === scope)?.label ?? "Unknown";

export const CreateAccessTokenSchema = yup.object({
  name: yup
    .string()
    .trim()
    .required("Name is required")
    .max(100, "Name can have at most 100 characters"),
  scope: yup
    .number<AccessTokenScopeDTO>()
    .oneOf(ACCESS_TOKEN_SCOPES.map((x) => x.value))
    .required("Access is required"),
});
