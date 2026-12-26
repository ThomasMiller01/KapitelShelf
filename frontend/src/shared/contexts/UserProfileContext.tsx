import type { ReactElement, ReactNode } from "react";
import { createContext, useCallback, useEffect, useState } from "react";

import type { UserDTO } from "../../lib/api/KapitelShelf.Api/api";
import { useAuth } from "../hooks/useAuth";
import { useLoadUser } from "../../features/user/hooks/api/useLoadUser";

export interface UserProfileContextProps {
  profile: UserDTO | null;
  setProfile: (profile: UserDTO) => void;
  clearProfile: () => void;
  syncProfile: () => void;
}

const PROFILE_KEY = "current.user.profile";

export const UserProfileContext = createContext<
  UserProfileContextProps | undefined
>(undefined);

export const UserProfileProvider = ({
  children,
}: {
  children: ReactNode;
}): ReactElement => {
  const { isAuthenticated } = useAuth();
  const [storedProfile, setProfileState] = useState<UserDTO | null>(null);

  // keep the profile when the session expires, but only use it while logged in
  const profile = isAuthenticated ? storedProfile : null;

  const { mutateAsync: mutateLoadProfile } = useLoadUser();

  // ignore the response if the profile was switched or cleared in the meantime
  const refreshProfile = useCallback(
    (profileId: string): void => {
      mutateLoadProfile(profileId).then((fetchedProfile) => {
        setProfileState((current) =>
          current?.id === profileId ? fetchedProfile : current,
        );
      });
    },
    [mutateLoadProfile],
  );

  // load profile after login
  useEffect(() => {
    if (!isAuthenticated) {
      return;
    }

    const stored = localStorage.getItem(`kapitelshelf.${PROFILE_KEY}`);
    if (stored) {
      const parsedProfile = JSON.parse(stored);
      setProfileState(parsedProfile);

      // update user profile from api
      refreshProfile(parsedProfile.id);
    }
  }, [isAuthenticated, refreshProfile]);

  // save when profile changes
  useEffect(() => {
    if (profile) {
      localStorage.setItem(
        `kapitelshelf.${PROFILE_KEY}`,
        JSON.stringify(profile)
      );
    }
  }, [profile]);

  const setProfile = (newProfile: UserDTO): void => {
    setProfileState(newProfile);
  };

  const clearProfile = (): void => {
    setProfileState(null);
    localStorage.removeItem(`kapitelshelf.${PROFILE_KEY}`);
  };

  const syncProfile = (): void => {
    if (!profile || !profile.id) {
      return;
    }

    refreshProfile(profile.id);
  };

  return (
    <UserProfileContext.Provider
      value={{ profile, setProfile, clearProfile, syncProfile }}
    >
      {children}
    </UserProfileContext.Provider>
  );
};
