import type { ShelfDTO } from "../../../lib/api/KapitelShelf.Api/api";

export const IsShelfShared = (shelf: ShelfDTO): boolean =>
  (shelf.members?.length ?? 0) > 0;

export const IsShelfOwner = (
  shelf: ShelfDTO,
  userId: string | undefined,
): boolean => shelf.owner?.id === userId;
