import { useState } from 'react';
import { signIn, signOut, type AuthResult } from './api';
import { AuthenticatedShell } from './components/AuthenticatedShell';
import { LoginPage } from './components/LoginPage';

const SESSION_KEY = 'eotc-icamis.session';

function restoreSession(): AuthResult | null {
  try {
    const raw = sessionStorage.getItem(SESSION_KEY);
    if (!raw) return null;
    const value: unknown = JSON.parse(raw);
    if (typeof value !== 'object' || value === null) return null;
    const candidate = value as Partial<AuthResult>;
    if (
      typeof candidate.userId !== 'string' ||
      typeof candidate.userName !== 'string' ||
      typeof candidate.churchId !== 'string' ||
      typeof candidate.accessToken !== 'string' ||
      typeof candidate.accessTokenExpiresAtUtc !== 'string' ||
      typeof candidate.refreshToken !== 'string'
    ) return null;
    return candidate as AuthResult;
  } catch {
    return null;
  }
}

export function App() {
  const [session, setSession] = useState<AuthResult | null>(restoreSession);
  const [notice, setNotice] = useState<string | null>(null);

  async function handleSignIn(details: { username: string; password: string }) {
    const result = await signIn(details.username, details.password);
    setNotice(null);
    try { sessionStorage.setItem(SESSION_KEY, JSON.stringify(result)); } catch { /* Session remains active until this tab reloads. */ }
    setSession(result);
  }

  async function handleSignOut() {
    const activeSession = session;
    try { sessionStorage.removeItem(SESSION_KEY); } catch { /* Continue sign out even if storage is unavailable. */ }
    setSession(null);
    if (!activeSession) return;

    try {
      await signOut(activeSession.refreshToken);
      setNotice(null);
    } catch {
      setNotice('You are signed out on this device, but the server could not revoke the refresh token.');
    }
  }

  if (!session) {
    return <LoginPage onSignIn={handleSignIn} statusMessage={notice ?? undefined} />;
  }

  return <AuthenticatedShell session={session} onSignOut={handleSignOut} />;
}
