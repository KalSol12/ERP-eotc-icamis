import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData, saveBusinessData } from '../api';

type User = { id: string; userName: string; displayName: string; isActive: boolean };
type Person = { id: string; fullName: string; code: string };

export function UserManagementWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const [users, setUsers] = useState<User[]>([]);
  const [people, setPeople] = useState<Person[]>([]);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const canViewUsers = permissions.includes('identity.users:View');
  const canCreateUsers = permissions.includes('identity.users:Create');

  useEffect(() => {
    let active = true;
    if (canViewUsers) void getBusinessData<User[]>('identity/users', accessToken)
      .then((rows) => { if (active) setUsers(rows); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (canCreateUsers && permissions.includes('identity.people:View')) void getBusinessData<Person[]>('identity/people', accessToken)
      .then((rows) => { if (active) setPeople(rows); }).catch(() => {});
    return () => { active = false; };
  }, [accessToken, canViewUsers, canCreateUsers, permissions, revision]);

  async function createUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData('identity/users', 'POST', {
        userName: value('userName'), password: value('password'), displayName: value('displayName'),
        personId: value('personId') || null,
      }, accessToken);
      form.reset(); setNotice('User account created.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to create user.'); }
    finally { setBusy(false); }
  }

  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Identity &amp; access</p><h2>User management</h2></div></div>
    {error && <p role="alert" className="governance-feedback is-error">{error}</p>}
    {notice && <p role="status" className="governance-feedback">{notice}</p>}
    {!canViewUsers && <p>Your account does not have permission to view user accounts.</p>}
    {canCreateUsers && <form className="governance-form" onSubmit={(event) => void createUser(event)}>
      <h3>Create user account</h3>
      <label className="governance-field"><span>Username</span><input name="userName" required maxLength={256} autoComplete="off" /></label>
      <label className="governance-field"><span>Display name</span><input name="displayName" required maxLength={300} /></label>
      <label className="governance-field"><span>Temporary password</span><input name="password" type="password" required minLength={8} autoComplete="new-password" /></label>
      {people.length > 0 && <label className="governance-field"><span>Link person record</span><select name="personId" defaultValue=""><option value="">No linked person</option>{people.map((person) => <option key={person.id} value={person.id}>{person.fullName} ({person.code})</option>)}</select></label>}
      <button className="governance-primary" disabled={busy}>Create account</button>
    </form>}
    {canViewUsers && <div className="governance-table-wrap"><table className="governance-table">
      <thead><tr><th>Username</th><th>Display name</th><th>Status</th></tr></thead>
      <tbody>{users.map((user) => <tr key={user.id}><td>{user.userName}</td><td>{user.displayName}</td><td>{user.isActive ? 'Active' : 'Inactive'}</td></tr>)}
        {!users.length && <tr><td colSpan={3}>No user accounts found.</td></tr>}</tbody>
    </table></div>}
  </div>;
}
