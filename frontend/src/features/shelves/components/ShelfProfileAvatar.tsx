import { Avatar, AvatarGroup, Tooltip } from "@mui/material";
import type { ReactElement } from "react";

import {
  ProfileImageTypeDTO,
  type ShelfDTO,
  type UserDTO,
} from "../../../lib/api/KapitelShelf.Api/api";
import {
  GetUserColor,
  ProfileImageTypeToSrc,
} from "../../user/utils/UserProfileUtils";

interface ProfileAvatarProps {
  user: UserDTO;
  size?: number;
}

export const ShelfProfileAvatar = ({
  user,
  size = 36,
}: ProfileAvatarProps): ReactElement => (
  <Avatar
    src={ProfileImageTypeToSrc[user.image ?? ProfileImageTypeDTO.NUMBER_0]}
    alt={user.username ?? ""}
    sx={{
      width: size,
      height: size,
      bgcolor: user.color || GetUserColor(user.username),
    }}
  />
);

interface ShelfPeopleProps {
  shelf: ShelfDTO;
  size?: number;
}

/**
 * The owner and members of a shelf.
 */
export const ShelfPeople = ({
  shelf,
  size = 28,
}: ShelfPeopleProps): ReactElement => {
  const members = shelf.members?.map((member) => member.username) ?? [];
  const people = [shelf.owner, ...(shelf.members ?? [])].filter(
    (user): user is UserDTO => user !== undefined,
  );

  return (
    <Tooltip
      title={`Owner: ${shelf.owner?.username} · Members: ${members.join(", ")}`}
    >
      <AvatarGroup
        max={5}
        sx={{
          "& .MuiAvatar-root": {
            width: size,
            height: size,
            fontSize: "0.75rem",
            borderColor: "background.paper",
          },
        }}
      >
        {people.map((user) => (
          <ShelfProfileAvatar key={user.id} user={user} size={size} />
        ))}
      </AvatarGroup>
    </Tooltip>
  );
};
