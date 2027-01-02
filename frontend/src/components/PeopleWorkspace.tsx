import { RecordTable } from './ui/RecordTable';
import { useEffect, useState, type FormEvent } from 'react';
import { WorkspaceFormDialog, WorkspaceFormPanel } from './ui/WorkspaceFormDialog';
import { getBusinessData, saveBusinessData, updatePersonProfile } from '../api';

type Person = { id: string; code: string; fullName: string; fullNameAm?: string; phone?: string; email?: string; isActive: boolean };

export function PeopleWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const [people, setPeople] = useState<Person[]>([]);
  const [revision, setRevision] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [editing, setEditing] = useState<Person | null>(null);
  useEffect(() => {
    let active = true;
    setLoading(true);
    void getBusinessData<Person[]>('identity/people', accessToken).then((rows) => { if (active) setPeople(rows); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, revision]);
  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const element = event.currentTarget;
    const data = new FormData(element);
    const value = (name: string) => String(data.get(name) ?? '').trim();
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData('identity/people', 'POST', {
        code: value('code'), firstName: value('firstName'), fullName: value('fullName'),
        fatherName: value('fatherName') || null, grandfatherName: value('grandfatherName') || null,
        phone: value('phone') || null, email: value('email') || null,
      }, accessToken);
      element.reset(); setNotice('Person created.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to create person.'); }
    finally { setBusy(false); }
  }
  async function saveProfile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!editing || busy) return;
    const data = new FormData(event.currentTarget);
    const value = (name: string) => String(data.get(name) ?? '').trim();
    const fullName = value('fullName');
    if (!fullName) { setError('Enter a full name.'); return; }
    setBusy(true); setError(''); setNotice('');
    try {
      await updatePersonProfile(editing.id, {
        fullName, fullNameAm: value('fullNameAm') || null,
        phone: value('phone') || null, email: value('email') || null,
      }, accessToken);
      setEditing(null); setNotice('Person profile updated.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to update person profile.'); }
    finally { setBusy(false); }
  }
  async function remove(person: Person) {
    if (!window.confirm(`Delete person ${person.code}? This cannot be undone.`)) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`identity/people/${person.id}`, 'DELETE', null, accessToken);
      setNotice('Person deleted.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to delete person.'); }
    finally { setBusy(false); }
  }
  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Identity</p><h2>People</h2></div></div>
    {error && <p role="alert" className="governance-feedback is-error">{error}</p>}
    {notice && <p role="status" className="governance-feedback">{notice}</p>}
    {!editing && permissions.includes('identity.people:Create') && <WorkspaceFormPanel title="Register a person" section="People" brand="People" editing={false} onClose={() => setError('')} saved={revision} busy={busy} error={error}><form className="governance-form" onSubmit={(e) => void create(e)}>
      <h3>Register a person</h3>
      {([['code', 'Code', true], ['firstName', 'First name', true], ['fatherName', 'Father name', false],
        ['grandfatherName', 'Grandfather name', false], ['fullName', 'Full name', true], ['phone', 'Phone', false],
        ['email', 'Email', false]] as const).map(([name, label, required]) => <label className="governance-field" key={name}>
        <span>{label}</span><input name={name} required={required} type={name === 'email' ? 'email' : 'text'} />
      </label>)}
      <button className="governance-primary" disabled={busy}>Save person</button>
    </form></WorkspaceFormPanel>}
    {editing && <WorkspaceFormDialog title={'Edit person profile · ' + editing.code} section="People" brand="People" busy={busy} error={error} onClose={() => { setEditing(null); setError(''); }}><form key={editing.id} className="governance-form" onSubmit={(e) => void saveProfile(e)}>
      <h3>Edit person profile · {editing.code}</h3>
      {([
        ['fullName', 'Full name', editing.fullName, 400, true],
        ['fullNameAm', 'Full name (Amharic)', editing.fullNameAm, 400, false],
        ['phone', 'Phone', editing.phone, 50, false],
        ['email', 'Email', editing.email, 256, false],
      ] as const).map(([name, label, initial, maxLength, required]) => <label className="governance-field" key={name}>
        <span>{label}</span><input name={name} defaultValue={initial ?? ''} maxLength={maxLength}
          required={required} type={name === 'email' ? 'email' : 'text'} />
      </label>)}
      <button className="governance-primary" disabled={busy}>Save changes</button>
      <button type="button" className="governance-action" disabled={busy}
        onClick={() => { setEditing(null); setError(''); }}>Cancel</button>
    </form></WorkspaceFormDialog>}
    {loading && <p role="status">Loading people…</p>}
    {!loading && !error && !people.length && <p>No people registered.</p>}
    <RecordTable><table className="governance-table">
      <thead><tr><th>Code</th><th>Name</th><th>Phone</th><th>Email</th><th>Active</th><th>Actions</th></tr></thead>
      <tbody>{people.map((p) => <tr key={p.id}><td>{p.code}</td><td>{p.fullName}</td><td>{p.phone ?? '—'}</td>
        <td>{p.email ?? '—'}</td><td>{p.isActive ? 'Yes' : 'No'}</td><td>
          {permissions.includes('identity.people:Edit') && <button type="button" className="governance-action" disabled={busy}
            onClick={() => { setEditing(p); setError(''); setNotice(''); }}>Edit</button>}
          {permissions.includes('identity.people:Delete') && <button type="button" className="governance-action is-destructive" disabled={busy}
            onClick={() => void remove(p)}>Delete</button>}
        </td></tr>)}</tbody>
    </table></RecordTable>
  </div>;
}
