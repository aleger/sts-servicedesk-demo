import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { api } from "./api";
import type { CurrentUser, LoginResult } from "./types";

const storageKey = "sts-servicedesk-token";

function storedToken(): string | null {
  return sessionStorage.getItem(storageKey);
}

type AuthState = {
  user: CurrentUser | null;
  token: string | null;
  ready: boolean;
  signIn: (email: string, password: string) => Promise<void>;
  signOut: () => void;
};

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(storedToken);
  // No stored token means there is nothing to load, so the first paint can show sign-in.
  // A stored token stays unready until /api/v1/me returns. Setting that in an effect
  // would render "Loading…" and then immediately render again.
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [ready, setReady] = useState(() => storedToken() === null);

  useEffect(() => {
    if (!token) {
      return;
    }

    let cancelled = false;
    api<CurrentUser>("/api/v1/me", { token })
      .then((me) => {
        if (!cancelled) setUser(me);
      })
      .catch(() => {
        sessionStorage.removeItem(storageKey);
        if (!cancelled) {
          setToken(null);
          setUser(null);
        }
      })
      .finally(() => {
        if (!cancelled) setReady(true);
      });

    return () => {
      cancelled = true;
    };
  }, [token]);

  const value = useMemo<AuthState>(
    () => ({
      user: token ? user : null,
      token,
      ready,
      async signIn(email, password) {
        const result = await api<LoginResult>("/api/v1/auth/demo-token", {
          body: { email, password },
        });
        sessionStorage.setItem(storageKey, result.accessToken);
        setUser(result.user);
        setToken(result.accessToken);
        setReady(true);
      },
      signOut() {
        sessionStorage.removeItem(storageKey);
        setToken(null);
        setUser(null);
      },
    }),
    [ready, token, user],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const value = useContext(AuthContext);
  if (!value) {
    throw new Error("useAuth must be used inside AuthProvider");
  }
  return value;
}
