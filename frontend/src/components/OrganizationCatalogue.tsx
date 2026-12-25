import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getOrganizationData, saveBusinessData } from '../api';

type Kind = 'types' | 'positions' | 'committees';
type Row = { id: string; [key: string]: unknown };
type Props = { kind: Kind; accessToken: string; permissions: string[] };
const page: Record<Kind, string> = { types: 'org.types', positions: 'org.positions', committees: 'org.committees' };
const singular: Record<Kind, string> = { types: 'unit type', positions: 'position', committees: 'committee' };

export function OrganizationCatalogue({ kind, accessToken, permissions }: Props) {
  const [rows, setRows] = useState<Row[]>([]);
  const [types, setTypes] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [editing, setEditing] = useState<Row | 'new' | null>(null);
  const [revision, setRevision] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const canCreate = permissions.includes(`${page[kind]}:Create`);
  const canEdit = permissions.includes(`${page[kind]}:Edit`);

  useEffect(() => {
    let active = true;
    setError('');
    void getOrganizationData<Row[]>(kind, accessToken).then((data) => { if (active) setRows(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (permissions.includes('org.types:View')) {
      void getOrganizationData<Row[]>('types', accessToken).then((data) => { if (active) setTypes(data); }).catch(() => {});
    }
    if (permissions.includes('org.units:View')) {
      void getOrganizationData<Row[]>('units', accessToken).then((data) => { if (active) setUnits(data); }).catch(() => {});
    }
    return () => { active = false; };
  }, [kind, accessToken, permissions, revision]);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    const body: Record<string, unknown> = { code: value('code'), name: value('name'), nameAm: value('nameAm') || null };
    if (kind === 'types') Object.assign(body, { isRoot: form.has('isRoot'), isLeafOnly: form.has('isLeafOnly'), sortOrder: Number(value('sortOrder') || 0) });
    if (kind === 'positions') Object.assign(body, { description: value('description') || null, organizationTypeId: value('organizationTypeId') || null });
    if (kind === 'committees') Object.assign(body, { description: value('description') || null, organizationUnitId: value('organizationUnitId') || null, formedDate: value('formedDate') || null });
    setBusy(true); setError(''); setNotice('');
    try {
      const id = editing && editing !== 'new' ? editing.id : null;
      await saveBusinessData(`organization/${kind}${id ? `/${id}` : ''}`, id ? 'PUT' : 'POST', body, accessToken);
      setEditing(null); setNotice('Record saved.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save.'); }
    finally { setBusy(false); }
  }

  async function status(row: Row) {
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`organization/${kind}/${row.id}/status`, 'PUT', { isActive: !row.isActive }, accessToken);
      setNotice(row.isActive ? 'Record deactivated.' : 'Record reactivated.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to change status.'); }
    finally { setBusy(false); }
  }

  const current = editing && editing !== 'new' ? editing : null;
  const initial = (key: string) => String(current?.[key] ?? '');
  function reference(name: string, label: string, options: Row[]) {
    return <label className="governance-field"><span>{label}</span>
      {options.length ? <select name={name} defaultValue={initial(name)}>
        <option value="">Any / none</option>
        {options.map((r) => <option key={r.id} value={r.id}>{String(r.name ?? r.id)}</option>)}
      </select> : <input name={name} defaultValue={initial(name)} placeholder="Optional ID" />}
    </label>;
  }
  return <>
    {error && <p role="alert" className="governance-feedback is-error">{error}</p>}
    {notice && <p role="status" className="governance-feedback">{notice}</p>}
    {canCreate && <button className="governance-primary" onClick={() => setEditing('new')}>Add {singular[kind]}</button>}
    {editing && <WorkspaceFormDialog title={`${current ? "Edit" : "Add"} ${singular[kind]}`} section={singular[kind]} brand="Organization" busy={busy} error={error} onClose={() => setEditing(null)}><form key={current?.id ?? 'new'} className="governance-form" onSubmit={(e) => void save(e)}>
      <h3>{current ? 'Edit' : 'Add'} {singular[kind]}</h3>
      {['code', 'name', 'nameAm'].map((key) => <label key={key} className="governance-field">
        <span>{key === 'nameAm' ? 'Name (Amharic)' : key === 'code' ? 'Code' : 'Name'}</span>
        <input name={key} defaultValue={initial(key)} required={key !== 'nameAm'} maxLength={key === 'code' ? 50 : 200} />
      </label>)}
      {kind === 'types' ? <>
        {['isRoot', 'isLeafOnly'].map((key) => <label key={key} className="governance-field">
          <span>{key === 'isRoot' ? 'Root type' : 'Leaf only'}</span><input type="checkbox" name={key} defaultChecked={Boolean(current?.[key])} />
        </label>)}
        <label className="governance-field"><span>Sort order</span><input name="sortOrder" type="number" defaultValue={initial('sortOrder') || '0'} required /></label>
      </> : <>
        <label className="governance-field"><span>Description</span><input name="description" maxLength={1000} defaultValue={initial('description')} /></label>
        {kind === 'positions' ? reference('organizationTypeId', 'Unit type', types) : <>
          {reference('organizationUnitId', 'Organization unit', units)}
          <label className="governance-field"><span>Formed date</span><input type="date" name="formedDate" defaultValue={initial('formedDate')} /></label>
        </>}
      </>}
      <button className="governance-primary" disabled={busy}>Save</button>
      <button type="button" className="governance-action" onClick={() => setEditing(null)}>Cancel</button>
    </form></WorkspaceFormDialog>}
    <RecordTable key={kind}><table className="governance-table">
      <thead><tr><th>Code</th><th>Name</th><th>Active</th><th>Actions</th></tr></thead>
      <tbody>{rows.map((row) => <tr key={row.id}><td>{String(row.code ?? '')}</td><td>{String(row.name ?? '')}</td>
        <td>{row.isActive ? 'Yes' : 'No'}</td><td>{canEdit && <>
          <button className="governance-action" onClick={() => setEditing(row)}>Edit</button>
          <button className="governance-action" disabled={busy} onClick={() => void status(row)}>{row.isActive ? 'Deactivate' : 'Reactivate'}</button>
        </>}</td></tr>)}
        {!rows.length && <tr><td className="governance-empty" colSpan={4}>No records found.</td></tr>}
      </tbody></table></RecordTable>
  </>;
}
