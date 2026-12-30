import React, { createContext, useContext, useEffect, useState } from 'react';
import {
  apiRequest,
  loadStoredSession,
  registerSessionChangeListener,
  saveStoredSession,
} from '../lib/apiClient';
import type { AuthTokenResponse, CurrentUser, WebLoginResponse } from '../types/api';

interface AuthContextValue {
  session: AuthTokenResponse | null;
  user: CurrentUser | null;
  pendingOnboardingToken: string | null;
  pendingEmail: string | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<'AUTHENTICATED' | 'CHANGE_PASSWORD'>;
  completeOnboardingPassword: (newPassword: string) => Promise<void>;
  logout: () => Promise<void>;
  clearOnboarding: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [session, setSession] = useState<AuthTokenResponse | null>(() => loadStoredSession());
  const [pendingOnboardingToken, setPendingOnboardingToken] = useState<string | null>(null);
  const [pendingEmail, setPendingEmail] = useState<string | null>(null);

  useEffect(() => {
    registerSessionChangeListener((next) => setSession(next));
  }, []);

  const login = async (email: string, password: string): Promise<'AUTHENTICATED' | 'CHANGE_PASSWORD'> => {
    const res = await apiRequest<WebLoginResponse>('/api/v1/auth/web/login', {
      method: 'POST',
      body: { email, password },
      skipAuth: true,
    });

    if (res.nextStep === 'CHANGE_PASSWORD') {
      setPendingOnboardingToken(res.onboardingToken ?? null);
      setPendingEmail(email.trim());
      return 'CHANGE_PASSWORD';
    }

    if (res.session) {
      saveStoredSession(res.session);
      setSession(res.session);
      setPendingOnboardingToken(null);
      setPendingEmail(null);
    }
    return 'AUTHENTICATED';
  };

  const completeOnboardingPassword = async (newPassword: string) => {
    if (!pendingOnboardingToken || !pendingEmail) {
      throw new Error('Onboarding session expired.');
    }

    await apiRequest('/api/v1/auth/web/change-password', {
      method: 'POST',
      body: { newPassword },
      token: pendingOnboardingToken,
      skipAuth: true,
    });

    await login(pendingEmail, newPassword);
  };

  const logout = async () => {
    const current = loadStoredSession();
    if (current?.accessToken) {
      try {
        await apiRequest('/api/v1/auth/web/logout', {
          method: 'POST',
          body: { refreshToken: current.refreshToken },
        });
      } catch {
        // Always clear local session even if server revoke failed
      }
    }
    saveStoredSession(null);
    setSession(null);
    setPendingOnboardingToken(null);
    setPendingEmail(null);
  };

  const clearOnboarding = () => {
    setPendingOnboardingToken(null);
    setPendingEmail(null);
  };

  return (
    <AuthContext.Provider
      value={{
        session,
        user: session?.user ?? null,
        pendingOnboardingToken,
        pendingEmail,
        isAuthenticated: Boolean(session?.accessToken && session?.user),
        login,
        completeOnboardingPassword,
        logout,
        clearOnboarding,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
