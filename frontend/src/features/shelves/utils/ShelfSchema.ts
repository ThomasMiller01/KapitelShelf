import * as yup from "yup";

export const ShelfSchema = yup.object({
  name: yup.string().trim().required("Name is required"),
  description: yup.string().defined(),
});

export type ShelfFormValues = yup.InferType<typeof ShelfSchema>;
