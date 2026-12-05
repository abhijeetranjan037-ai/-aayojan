import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { authApi } from '../api/services';
import { tokenStorage } from '../api/client';
import type { AppRole, AuthResponse, UserProfile } from '../types/models';

interface AuthContextValue {
  user: UserProfile | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<UserProfile>;
  register: (payload: {
    fullName: string;
    email: string;
    password: string;
    phoneNumber?: string;
    department?: string;
    jobTitle?: string;
  }) => Promise<UserProfile>;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
  hasRole: (...roles: AppRole[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserProfile | null>(() => {
    const raw = tokenStorage.getUserJson();
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      return null;
    }
  });
  const [isLoading, setIsLoading] = useState<boolean>(() => Boolean(tokenStorage.getAccessToken()));

  const applyAuth = useCallback((auth: AuthResponse): UserProfile => {
    tokenStorage.setSession(auth);
    setUser(auth.user);
    return auth.user;
  }, []);

  const refreshProfile = useCallback(async () => {
    if (!tokenStorage.getAccessToken()) {
      setUser(null);
      setIsLoading(false);
      return;
    }
    try {
      const profile = await authApi.me();
      tokenStorage.setUserJson(JSON.stringify(profile));
      setUser(profile);
    } catch {
      tokenStorage.clear();
      setUser(null);
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void refreshProfile();
  }, [refreshProfile]);

  useEffect(() => {
    const handleUnauthorized = () => {
      tokenStorage.clear();
      setUser(null);
    };
    window.addEventListener('aayojan:unauthorized', handleUnauthorized);
    return () => window.removeEventListener('aayojan:unauthorized', handleUnauthorized);
  }, []);

  const login = useCallback(
    async (email: string, password: string) => {
      const auth = await authApi.login(email, password);
      return applyAuth(auth);
    },
    [applyAuth]
  );

  const register = useCallback(
    async (payload: {
      fullName: string;
      email: string;
      password: string;
      phoneNumber?: string;
      department?: string;
      jobTitle?: string;
    }) => {
      const auth = await authApi.register(payload);
      return applyAuth(auth);
    },
    [applyAuth]
  );

  const logout = useCallback(async () => {
    const rt = tokenStorage.getRefreshToken();
    try {
      if (rt) {
        await authApi.logout(rt);
      }
    } catch {
      // Ignore logout API errors during local cleanup
    } finally {
      tokenStorage.clear();
      setUser(null);
    }
  }, []);

  const hasRole = useCallback(
    (...roles: AppRole[]) => {
      if (!user) return false;
      return roles.some((role) => user.roles.includes(role));
    },
    [user]
  );

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: Boolean(user),
        isLoading,
        login,
        register,
        logout,
        refreshProfile,
        hasRole,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}
