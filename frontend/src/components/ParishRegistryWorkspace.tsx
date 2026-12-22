import { useEffect, useState, type FormEvent } from 'react';
import { getOrganizationData, getParishData, getPeople, saveParishData } from '../api';

type Props = { accessToken: string; permissions: string[] };
type Row = { id: string; [key: string]: unknown };
type Section = 'memberships' | 'households' | 'sacraments';
type Mode = 'new' | 'edit' | 'status' | 'unit' | 'householdMember' | 'history' | 'householdList';
type Field = { name: string; label: string; type?: 'date' | 'number' | 'person' | 'unit' | 'household' | 'status' | 'relationship' | 'sacrament'; optional?: boolean };

const sections: { id: Section; label: string; page: string; columns: string[] }[] = [
  { id: 'memberships', label: 'Members', page: 'registry.memberships', columns: ['memberNumber', 'personId', 'status', 'joinedDate', 'endedDate'] },
  { id: 'households', label: 'Households', page: 'registry.households', columns: ['householdNumber', 'name', 'address', 'phone'] },
  { id: 'sacraments', label: 'Sacrament register', page: 'registry.sacraments', columns: ['entryNumber', 'type', 'personId', 'eventDate', 'location'] },
];
const choices = {
  status: ['Active', 'Inactive', 'Transferred', 'Deceased'],
  relationship: ['Head', 'Spouse', 'Child', 'Parent', 'Other'],
  sacrament: ['Baptism', 'Marriage', 'Funeral'],
};
const memberFields: Field[] = [
  { name: 'memberNumber', label: 'Member number' }, { name: 'personId', label: 'Person', type: 'person' },
  { name: 'householdId', label: 'Household', type: 'household', optional: true },
  { name: 'joinedDate', label: 'Joined date', type: 'date' }, { name: 'status', label: 'Status', type: 'status' },
  { name: 'endedDate', label: 'Ended date', type: 'date', optional: true }, { name: 'notes', label: 'Notes', optional: true },
];
const householdFields: Field[] = [
  { name: 'householdNumber', label: 'Household number' }, { name: 'name', label: 'Name' },
  { name: 'headOfHouseholdPersonId', label: 'Household head', type: 'person', optional: true },
  { name: 'address', label: 'Address', optional: true }, { name: 'phone', label: 'Phone', optional: true },
];
const sacramentFields: Field[] = [
  { name: 'entryNumber', label: 'Entry number' }, { name: 'type', label: 'Type', type: 'sacrament' },
  { name: 'personId', label: 'Person', type: 'person' }, { name: 'relatedPersonId', label: 'Related person', type: 'person', optional: true },
  { name: 'householdId', label: 'Household', type: 'household', optional: true }, { name: 'eventDate', label: 'Event date', type: 'date' },
  { name: 'location', label: 'Location', optional: true }, { name: 'officiant', label: 'Officiant', optional: true },
  { name: 'correctsEntryId', label: 'Original entry ID', optional: true }, { name: 'correctionReason', label: 'Correction reason', optional: true },
  { name: 'notes', label: 'Notes', optional: true },
];

export function ParishRegistryWorkspace({ accessToken, permissions }: Props) {
  const visible = sections.filter((s) => permissions.includes(`${s.page}:View`));
  const [section, setSection] = useState<Section>('memberships');
  const selected = visible.find((s) => s.id === section) ?? visible[0];
  const [rows, setRows] = useState<Row[]>([]);
  const [people, setPeople] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [households, setHouseholds] = useState<Row[]>([]);
  const [mode, setMode] = useState<Mode | null>(null);
  const [item, setItem] = useState<Row | null>(null);
  const [history, setHistory] = useState<Row[]>([]);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const sectionId = selected?.id;

  useEffect(() => {
    if (!sectionId) return;
    let active = true;
    setError('');
    void getParishData<Row[]>(sectionId, accessToken).then((data) => { if (active) setRows(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    void getPeople(accessToken).then((data) => { if (active) setPeople(data); }).catch(() => {});
    void getOrganizationData<Row[]>('units', accessToken).then((data) => { if (active) setUnits(data); }).catch(() => {});
    void getParishData<Row[]>('households', accessToken).then((data) => { if (active) setHouseholds(data); }).catch(() => {});
    return () => { active = false; };
  }, [sectionId, accessToken, revision]);

  function open(next: Mode, row: Row | null = null) {
    setMode(next); setItem(row); setError(''); setNotice(''); setHistory([]);
    if (next === 'history' && row) {
      void Promise.all([getParishData<Row[]>(`memberships/${row.id}/history`, accessToken),
        getParishData<Row[]>(`memberships/${row.id}/units`, accessToken)])
        .then(([statuses, terms]) => setHistory([...statuses.map((x) => ({ ...x, kind: 'Status' })), ...terms.map((x) => ({ ...x, kind: 'Unit' }))]))
        .catch((e: Error) => setError(e.message));
    }
    if (next === 'householdList' && row) {
      void getParishData<Row[]>(`households/${row.id}/members`, accessToken)
        .then(setHistory).catch((e: Error) => setError(e.message));
    }
  }

  let fields: Field[] = sectionId === 'memberships' ? memberFields : sectionId === 'households' ? householdFields : sacramentFields;
  if (mode === 'edit' && sectionId === 'memberships') fields = memberFields.filter((f) => ['memberNumber', 'householdId', 'notes'].includes(f.name));
  if (mode === 'status') fields = [{ name: 'status', label: 'New status', type: 'status' }, { name: 'effectiveDate', label: 'Effective date', type: 'date' }];
  if (mode === 'unit') fields = [{ name: 'organizationUnitId', label: 'Organization unit', type: 'unit' }, { name: 'startDate', label: 'Start date', type: 'date' }];
  if (mode === 'householdMember') fields = [{ name: 'personId', label: 'Person', type: 'person' }, { name: 'relationship', label: 'Relationship', type: 'relationship' }];

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!sectionId || !mode) return;
    const data = new FormData(event.currentTarget);
    const body: Record<string, unknown> = {};
    for (const field of fields) {
      const value = String(data.get(field.name) ?? '').trim();
      body[field.name] = value === '' ? null : ['status', 'relationship', 'sacrament', 'number'].includes(field.type ?? '') ? Number(value) : value;
    }
    let path: string = sectionId;
    let method: 'POST' | 'PUT' = 'POST';
    if (mode === 'edit' && item) { path += `/${item.id}`; method = 'PUT'; }
    if (mode === 'status' && item) { path += `/${item.id}/status`; method = 'PUT'; }
    if (mode === 'unit' && item) path += `/${item.id}/units`;
    if (mode === 'householdMember' && item) path += `/${item.id}/members`;
    setBusy(true); setError('');
    try {
      await saveParishData(path, method, body, accessToken);
      setMode(null); setItem(null); setNotice('Changes saved.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save.'); }
    finally { setBusy(false); }
  }

  function options(type?: Field['type']): { value: string; label: string }[] | null {
    if (type === 'status' || type === 'relationship' || type === 'sacrament') return choices[type].map((label, i) => ({ value: String(i), label }));
    const list = type === 'person' ? people : type === 'unit' ? units : type === 'household' ? households : null;
    return list?.map((row) => ({ value: row.id, label: String(row.fullName ?? row.name ?? row.id) })) ?? null;
  }
  function display(key: string, row: Row) {
    const value = row[key];
    if (value === null || value === undefined) return '—';
    if (key === 'personId') return people.find((p) => p.id === value)?.fullName as string ?? String(value);
    if (key === 'status' || key === 'type') return choices[key === 'status' ? 'status' : 'sacrament'][Number(value)] ?? String(value);
    return String(value);
  }
  async function endTerm(term: Row) {
    if (!item) return;
    const date = window.prompt('End date (YYYY-MM-DD)');
    if (!date) return;
    setBusy(true); setError('');
    try {
      await saveParishData(`memberships/${item.id}/units/${term.id}/end`, 'PUT', { endDate: date }, accessToken);
      open('history', item); setNotice('Association ended.');
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to end association.'); }
    finally { setBusy(false); }
  }

  if (!selected) return <p>No Parish Registry pages are available.</p>;
  const canCreate = permissions.includes(`${selected.page}:Create`);
  const canEdit = permissions.includes(`${selected.page}:Edit`);
  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Parish Registry</p><h2>{selected.label}</h2></div></div>
    <nav className="governance-tabs" aria-label="Parish Registry sections">
      {visible.map((s) => <button key={s.id} className={s.id === selected.id ? 'governance-tab is-active' : 'governance-tab'}
        onClick={() => { setSection(s.id); setMode(null); setRows([]); setNotice(''); }}>{s.label}</button>)}
    </nav>
    {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
    {notice && <p className="governance-feedback" role="status">{notice}</p>}
    {canCreate && <button className="governance-primary" type="button" onClick={() => open('new')}>Add record</button>}
    {mode && mode !== 'history' && mode !== 'householdList' && <form key={`${mode}-${item?.id ?? 'new'}`} className="governance-form" onSubmit={(e) => void submit(e)}>
      <h3>{mode === 'new' ? 'Add record' : mode === 'edit' ? 'Edit record' : mode === 'status' ? 'Change status' : mode === 'unit' ? 'Associate unit' : 'Add household member'}</h3>
      {fields.map((field) => {
        const list = options(field.type);
        const value = mode === 'edit' ? String(item?.[field.name] ?? '') : '';
        return <label className="governance-field" key={field.name}><span>{field.label}</span>
          {list ? <select name={field.name} required={!field.optional} defaultValue={value || (field.type === 'status' || field.type === 'relationship' || field.type === 'sacrament' ? '0' : '')}>
            <option value="">{field.optional ? 'None' : 'Select'}</option>
            {list.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
          </select> : <input name={field.name} type={field.type === 'date' ? 'date' : 'text'} defaultValue={value} required={!field.optional} />}
        </label>;
      })}
      <button className="governance-primary" disabled={busy}>Save</button>
      <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
    </form>}
    {mode === 'history' && item && <div className="governance-form">
      <h3>Membership history</h3>
      {history.map((entry) => <p key={entry.id}>{String(entry.kind)} · {String(entry.effectiveDate ?? entry.startDate)} · {entry.kind === 'Status'
        ? choices.status[Number(entry.status)] : String(entry.organizationUnitId)}
        {entry.kind === 'Unit' && !entry.endDate && canEdit && <button className="governance-action" disabled={busy} onClick={() => void endTerm(entry)}>End</button>}</p>)}
      <button className="governance-action" onClick={() => setMode(null)}>Close</button>
    </div>}
    {mode === 'householdList' && item && <div className="governance-form">
      <h3>Household members</h3>
      {history.map((entry) => <p key={entry.id}>
        {people.find((person) => person.id === entry.personId)?.fullName as string ?? String(entry.personId)}
        {' · '}{choices.relationship[Number(entry.relationship)]}
      </p>)}
      {!history.length && <p>No household members listed.</p>}
      {canCreate && <button className="governance-primary" onClick={() => open('householdMember', item)}>Add member</button>}
      <button className="governance-action" onClick={() => setMode(null)}>Close</button>
    </div>}
    <div className="governance-table-wrap"><table className="governance-table">
      <thead><tr>{selected.columns.map((c) => <th key={c}>{c.replace(/([A-Z])/g, ' $1')}</th>)}<th>Actions</th></tr></thead>
      <tbody>{rows.map((row) => <tr key={row.id}>{selected.columns.map((c) => <td key={c}>{display(c, row)}</td>)}
        <td>{canEdit && selected.id !== 'sacraments' && <button className="governance-action" onClick={() => open('edit', row)}>Edit</button>}
          {selected.id === 'memberships' && <button className="governance-action" onClick={() => open('history', row)}>History</button>}
          {canEdit && selected.id === 'memberships' && <><button className="governance-action" onClick={() => open('status', row)}>Status</button>
            <button className="governance-action" onClick={() => open('unit', row)}>Associate unit</button></>}
          {canCreate && selected.id === 'households' && <button className="governance-action" onClick={() => open('householdMember', row)}>Add member</button>}
          {selected.id === 'households' && <button className="governance-action" onClick={() => open('householdList', row)}>Members</button>}
        </td></tr>)}
        {!rows.length && <tr><td className="governance-empty" colSpan={selected.columns.length + 1}>No records found.</td></tr>}
      </tbody></table></div>
  </div>;
}
