import * as yup from "yup";

import { NewPasswordSchema } from "../../auth/utils/AuthSchema";

export const CreateAccountSchema = yup.object({
  username: yup.string().required("Username is required"),
  password: NewPasswordSchema,
  role: yup.string().required("Role is required"),
});

export const ApproveAccountSchema = yup.object({
  role: yup.string().required("Role is required"),
});

// an account without a role is waiting for approval
export const EditAccountSchema = yup.object({
  username: yup.string().required("Username is required"),
  role: yup.string().defined(),
});

export const ResetPasswordSchema = yup.object({
  newPassword: NewPasswordSchema,
});

export const ChangePasswordSchema = yup.object({
  currentPassword: yup.string().required("Current password is required"),
  newPassword: NewPasswordSchema,
  confirmPassword: yup
    .string()
    .required("Please repeat the password")
    .oneOf([yup.ref("newPassword")], "Passwords do not match"),
});
