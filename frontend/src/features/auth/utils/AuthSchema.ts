import * as yup from "yup";

// must match the password rules of the api
export const MIN_PASSWORD_LENGTH = 15;

// must match the setup code rules of the api
const MIN_CODE_LENGTH = 32;
const MAX_CODE_LENGTH = 256;

export const LoginSchema = yup.object({
  username: yup.string().required("Username is required"),
  password: yup.string().required("Password is required"),
});

export type LoginFormValues = yup.InferType<typeof LoginSchema>;

const SetupCodeSchema = yup
  .string()
  .trim()
  .required("Setup code is required")
  .matches(new RegExp(`^.{${MIN_CODE_LENGTH},${MAX_CODE_LENGTH}}$`), {
    message: `Setup code must have ${MIN_CODE_LENGTH} to ${MAX_CODE_LENGTH} characters`,
    excludeEmptyString: true,
  });

export const IsSetupCodeValid = (code: string): boolean =>
  SetupCodeSchema.isValidSync(code);

export const NewPasswordSchema = yup
  .string()
  .required("Password is required")
  .min(
    MIN_PASSWORD_LENGTH,
    `Password must have at least ${MIN_PASSWORD_LENGTH} characters`,
  );

export const SetupSchema = yup.object({
  code: SetupCodeSchema,
  username: yup.string().required("Username is required"),
  password: NewPasswordSchema,
  confirmPassword: yup
    .string()
    .required("Please repeat the password")
    .oneOf([yup.ref("password")], "Passwords do not match"),
});

export type SetupFormValues = yup.InferType<typeof SetupSchema>;
