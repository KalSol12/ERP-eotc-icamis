import { useState } from 'react';
import { signIn, signOut, type AuthResult } from './api';
import { AuthenticatedShell } from './components/AuthenticatedShell';
import { LoginPage } from './components/LoginPage';

export function App() {
  const [session, setSession] = useState<AuthResult | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  async function handleSignIn(details: { username: string; password: string }) {
    const result = await signIn(details.username, details.password);
    setNotice(null);
    setSession(result);
  }

  async function handleSignOut() {
    const activeSession = session;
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
