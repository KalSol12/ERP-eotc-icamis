import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormPanel } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { addOrganizationTerm, endOrganizationTerm, getOrganizationData, getPeople } from '../api';

type Entry = { id: string; [key: string]: unknown };
type Props = { kind: 'memberships' | 'assignments'; accessToken: string; permissions: string[] };
const today = () => new Date().toISOString().slice(0, 10);

export function OrganizationTerms({ kind, accessToken, permissions }: Props) {
  const member = kind === 'memberships';
  const page = member ? 'org.committees' : 'org.assignments';
  const [rows, setRows] = useState<Entry[]>([]);
  const [options, setOptions] = useState<Record<string, Entry[]>>({});
  const [revision, setRevision] = useState(0);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [ending, setEnding] = useState<string | null>(null);
  const [positionId, setPositionId] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  useEffect(() => {
    let current = true;
    setLoading(true);
    setError('');
    void getOrganizationData<Entry[]>(kind, accessToken)
      .then((data) => { if (current) setRows(data); })
      .catch((cause: unknown) => { if (current) setError(cause instanceof Error ? cause.message : 'Unable to load terms.'); })
      .finally(() => { if (current) setLoading(false); });
    const sources = [
      ...(member ? [['committees', 'org.committees']] : [['positions', 'org.positions'], ['units', 'org.units']]),
    ];
    void Promise.all(sources.filter(([, pageCode]) => permissions.includes(`${pageCode}:View`)).map(async ([source]) => {
      try { return [source, await getOrganizationData<Entry[]>(source, accessToken)] as const; }
      catch { return [source, []] as const; }
    })).then(async (entries) => {
      let people: Entry[] = [];
      if (permissions.includes('identity.people:View')) {
        try { people = (await getPeople(accessToken)).map((person) => ({ ...person })); } catch { /* ID entry remains available */ }
      }
      if (current) setOptions({ ...Object.fromEntries(entries), people });
    });
    return () => { current = false; };
  }, [kind, accessToken, permissions, revision, member]);

  function field(name: string, label: string, source: string) {
    const positionType = options.positions?.find((item) => item.id === positionId)?.organizationTypeId;
    const items = options[source]?.filter((item) =>
      item.isActive && (source !== 'units' || !positionType || item.organizationTypeId === positionType));
    return (
      <label className="governance-field">
        <span>{label}</span>
        {options[source]?.length ? (
          <select name={name} required defaultValue="" key={source === 'units' ? positionId : name}
            onChange={source === 'positions' ? (event) => setPositionId(event.target.value) : undefined}>
            <option value="" disabled>Select {label.toLowerCase()}</option>
            {(items ?? []).map((item) => <option key={item.id} value={item.id}>
              {String(item.fullName ?? item.name ?? item.id)}
            </option>)}
          </select>
        ) : <input name={name} placeholder={`${label} ID`} required />}
      </label>
    );
  }

  function name(source: string, id: unknown) {
    const item = options[source]?.find((entry) => entry.id === id);
    return String(item?.fullName ?? item?.name ?? id ?? '—');
  }

  async function save(event: FormEvent<HTMLFormElement>, endId?: string) {
    event.preventDefault();
    const element = event.currentTarget;
    const form = new FormData(element);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    setBusy(true);
    setError('');
    setNotice('');
    try {
      if (endId) {
        await endOrganizationTerm(`${kind}/${endId}`, value('endDate'), accessToken);
        setEnding(null);
      } else if (member) {
        await addOrganizationTerm(`committees/${value('committeeId')}/memberships`, {
          personId: value('personId'), roleInCommittee: value('roleInCommittee'), startDate: value('startDate'),
        }, accessToken);
      } else {
        await addOrganizationTerm('assignments', {
          personId: value('personId'), positionId: value('positionId'),
          organizationUnitId: value('organizationUnitId'), startDate: value('startDate'), isPrimary: form.has('isPrimary'),
        }, accessToken);
      }
      element.reset();
      if (!endId) setPositionId('');
      setNotice(endId ? 'Term ended. History has been retained.' : 'Term recorded.');
      setRevision((n) => n + 1);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Unable to save the term.');
    } finally { setBusy(false); }
  }

  return (
    <>
      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}
      {permissions.includes(`${page}:Create`) && (
        <WorkspaceFormPanel title={member ? "Add committee member" : "Add office assignment"} section={member ? "Committee members" : "Office assignments"} brand="Organization" busy={busy} error={error} editing={false} saved={revision} onClose={() => {}}><form className="governance-form" onSubmit={(event) => void save(event)}>
          <h3>{member ? 'Add committee member' : 'Add office assignment'}</h3>
          {field('personId', 'Person', 'people')}
          {member ? <>
            {field('committeeId', 'Committee', 'committees')}
            <label className="governance-field"><span>Committee role</span><input name="roleInCommittee" maxLength={100} required /></label>
          </> : <>
            {field('positionId', 'Position', 'positions')}
            {field('organizationUnitId', 'Organization unit', 'units')}
            <label className="governance-checkbox"><input type="checkbox" name="isPrimary" /> Primary assignment</label>
          </>}
          <label className="governance-field"><span>Start date</span><input name="startDate" type="date" defaultValue={today()} required /></label>
          <button className="governance-primary" disabled={busy}>Save</button>
        </form></WorkspaceFormPanel>
      )}
      <>
        {loading ? <p role="status">Loading…</p> : <RecordTable key={kind}><table className="governance-table">
          <thead><tr><th>Person</th><th>{member ? 'Committee' : 'Position'}</th>
            <th>{member ? 'Role' : 'Unit'}</th><th>Start</th><th>End</th><th>Active</th>
            {!member && <th>Primary</th>}{permissions.includes(`${page}:Edit`) && <th>Action</th>}
          </tr></thead>
          <tbody>{rows.map((row) => <tr key={row.id}>
            <td>{name('people', row.personId)}</td>
            <td>{member ? name('committees', row.committeeId) : name('positions', row.positionId)}</td>
            <td>{member ? String(row.roleInCommittee) : name('units', row.organizationUnitId)}</td>
            <td>{String(row.startDate)}</td><td>{String(row.endDate ?? '—')}</td>
            <td>{row.isActive ? 'Yes' : 'No'}</td>
            {!member && <td>{row.isPrimary ? 'Yes' : 'No'}</td>}
            {permissions.includes(`${page}:Edit`) && <td>{Boolean(row.isActive) && (ending === row.id
              ? <form onSubmit={(event) => void save(event, row.id)}>
                <input aria-label="End date" name="endDate" type="date" min={String(row.startDate)} max={today()} defaultValue={today()} required />
                <button disabled={busy}>Confirm end</button>
                <button type="button" onClick={() => setEnding(null)}>Cancel</button>
              </form>
              : <button className="governance-action" type="button" onClick={() => setEnding(row.id)}>End term</button>)}</td>}
          </tr>)}
          {!rows.length && <tr><td colSpan={8} className="governance-empty">No terms found.</td></tr>}
          </tbody>
        </table></RecordTable>}
      </>
    </>
  );
}
