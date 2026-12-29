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

interface ProfileAvatarsProps {
  users: UserDTO[];
  tooltip: string;
  size?: number;
}

/**
 * The overlapping images of several profiles.
 */
export const ProfileAvatars = ({
  users,
  tooltip,
  size = 28,
}: ProfileAvatarsProps): ReactElement => (
  <Tooltip title={tooltip}>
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
      {users.map((user) => (
        <ShelfProfileAvatar key={user.id} user={user} size={size} />
      ))}
    </AvatarGroup>
  </Tooltip>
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
  size,
}: ShelfPeopleProps): ReactElement => {
  const members = shelf.members?.map((member) => member.username) ?? [];
  const people = [shelf.owner, ...(shelf.members ?? [])].filter(
    (user): user is UserDTO => user !== undefined,
  );

  return (
    <ProfileAvatars
      users={people}
      tooltip={`Owner: ${shelf.owner?.username} · Members: ${members.join(", ")}`}
      size={size}
    />
  );
};
