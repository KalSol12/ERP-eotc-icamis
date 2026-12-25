import { useEffect, useState } from 'react';
import { setActiveSession, signIn, signOut, subscribeSession, type AuthResult } from './api';
import { AuthenticatedShell } from './components/AuthenticatedShell';
import { LoginPage } from './components/LoginPage';

export function App() {
  const [session, setSession] = useState<AuthResult | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  // A silent token refresh (or a failed one) replaces the session from inside the request helper.
  useEffect(() => {
    subscribeSession((next) => {
      setSession(next);
      if (next === null) setNotice('Your session expired. Please sign in again.');
    });
  }, []);

  async function handleSignIn(details: { username: string; password: string }) {
    const result = await signIn(details.username, details.password);
    setActiveSession(result);
    setNotice(null);
    setSession(result);
  }

  async function handleSignOut() {
    const active = session;
    setActiveSession(null);
    setSession(null);
    if (!active) return;

    try {
      await signOut(active.refreshToken);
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
