import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormPanel } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { createOrganizationUnit, getOrganizationData, setOrganizationActive, updateOrganizationUnit } from '../api';
import { OrganizationTerms } from './OrganizationTerms';
import { OrganizationCatalogue } from './OrganizationCatalogue';

type Props = { accessToken: string; permissions: string[] };
type Item = {
  id: string;
  code?: string;
  name?: string;
  nameAm?: string | null;
  parentId?: string | null;
  organizationTypeId?: string | null;
  organizationUnitId?: string | null;
  isActive?: boolean;
  [key: string]: unknown;
};

const sections = [
  { id: 'units', label: 'Organization units', page: 'org.units', columns: ['code', 'name', 'nameAm', 'organizationTypeId', 'parentId', 'isActive'] },
  { id: 'types', label: 'Unit types', page: 'org.types', columns: ['code', 'name', 'nameAm', 'isRoot', 'isLeafOnly', 'isActive'] },
  { id: 'positions', label: 'Positions', page: 'org.positions', columns: ['code', 'name', 'nameAm', 'organizationTypeId', 'isActive'] },
  { id: 'committees', label: 'Committees', page: 'org.committees', columns: ['code', 'name', 'nameAm', 'organizationUnitId', 'isActive'] },
  { id: 'memberships', label: 'Committee members', page: 'org.committees', columns: [] },
  { id: 'assignments', label: 'Position assignments', page: 'org.assignments', columns: ['personId', 'positionId', 'organizationUnitId', 'startDate', 'endDate', 'isPrimary', 'isActive'] },
] as const;

type Section = typeof sections[number]['id'];
const labels: Record<string, string> = {
  code: 'Code', name: 'Name', nameAm: 'Name (Amharic)', organizationTypeId: 'Unit type',
  parentId: 'Parent unit', organizationUnitId: 'Organization unit', isActive: 'Active',
  isRoot: 'Root type', isLeafOnly: 'Leaf only', personId: 'Person ID', positionId: 'Position',
  startDate: 'Start date', endDate: 'End date', isPrimary: 'Primary',
};

function depthOf(item: Item, units: Item[]): number {
  const byId = new Map(units.map((unit) => [unit.id, unit]));
  const visited = new Set([item.id]);
  let parent = item.parentId;
  let depth = 0;
  while (parent && byId.has(parent) && !visited.has(parent)) {
    visited.add(parent);
    depth++;
    parent = byId.get(parent)?.parentId;
  }
  return depth;
}

export function OrganizationWorkspace({ accessToken, permissions }: Props) {
  const visible = sections.filter((section) => permissions.includes(`${section.page}:View`));
  const [active, setActive] = useState<Section | null>(null);
  const selected = visible.find((section) => section.id === active) ?? visible[0];
  const [rows, setRows] = useState<Item[]>([]);
  const [lookups, setLookups] = useState<Record<string, Item[]>>({});
  const [revision, setRevision] = useState(0);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [editing, setEditing] = useState<Item | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const sectionId = selected?.id;
  const canChangeStatus = (sectionId === 'units' && permissions.includes('org.units:Edit'))
    || (sectionId === 'positions' && permissions.includes('org.positions:Edit'));

  async function changeStatus(item: Item) {
    if (sectionId !== 'units' && sectionId !== 'positions') return;
    setError('');
    setNotice('');
    setSaving(true);
    try {
      await setOrganizationActive(sectionId, item.id, !item.isActive, accessToken);
      setEditing(null);
      setNotice(item.isActive ? 'Record deactivated.' : 'Record reactivated.');
      setRevision((value) => value + 1);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Unable to change the record status.');
    } finally {
      setSaving(false);
    }
  }

  useEffect(() => {
    if (!sectionId || sectionId === 'memberships' || sectionId === 'assignments') return;
    let current = true;
    setLoading(true);
    setRows([]);
    setError('');
    void getOrganizationData<Item[]>(sectionId, accessToken)
      .then((items) => { if (current) setRows(items); })
      .catch((cause: unknown) => { if (current) setError(cause instanceof Error ? cause.message : 'Unable to load organization data.'); })
      .finally(() => { if (current) setLoading(false); });
    return () => { current = false; };
  }, [sectionId, accessToken, revision]);

  useEffect(() => {
    let current = true;
    const available = sections.filter((section) =>
      ['types', 'units', 'positions'].includes(section.id) && permissions.includes(`${section.page}:View`));
    void Promise.all(available.map(async (section) => {
      try {
        return [section.id, await getOrganizationData<Item[]>(section.id, accessToken)] as const;
      } catch {
        return [section.id, []] as const;
      }
    })).then((entries) => {
      if (current) setLookups(Object.fromEntries(entries));
    });
    return () => { current = false; };
  }, [accessToken, permissions, revision]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    setSaving(true);
    setError('');
    setNotice('');
    try {
      if (editing) {
        await updateOrganizationUnit(editing.id, {
          code: value('code'), name: value('name'), nameAm: value('nameAm') || null, description: value('description'),
          parentId: value('parentId') || null, sortOrder: Number(value('sortOrder') || 0),
        }, accessToken);
      } else await createOrganizationUnit({
        organizationTypeId: value('organizationTypeId'),
        parentId: value('parentId') || null,
        code: value('code'),
        name: value('name'),
        nameAm: value('nameAm') || null,
        description: value('description') || null,
        sortOrder: Number(value('sortOrder') || 0),
      }, accessToken);
      formElement.reset();
      setNotice(editing ? 'Organization unit updated.' : 'Organization unit created.');
      setEditing(null);
      setRevision((value) => value + 1);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Unable to create the unit.');
    } finally {
      setSaving(false);
    }
  }

  function display(column: string, item: Item): string {
    const value = item[column];
    if (value === null || value === undefined || value === '') return '—';
    if (typeof value === 'boolean') return value ? 'Yes' : 'No';
    const lookup = column === 'organizationTypeId' ? 'types'
      : column === 'parentId' || column === 'organizationUnitId' ? 'units'
        : column === 'positionId' ? 'positions' : null;
    const match = lookup ? lookups[lookup]?.find((entry) => entry.id === value) : undefined;
    return match ? `${match.code} · ${match.name}` : String(value);
  }

  if (!selected) return <p className="governance-muted">No organization pages are available.</p>;
  return (
    <div className="governance-workspace">
      <div className="governance-heading">
        <div>
          <p className="workspace-eyebrow">Organization</p>
          <h2>{selected.label}</h2>
        </div>
        <p>Explore the church structure, positions, and committees.</p>
      </div>
      <nav className="governance-tabs" aria-label="Organization sections">
        {visible.map((section) => (
          <button key={section.id} type="button"
            className={selected.id === section.id ? 'governance-tab is-active' : 'governance-tab'}
            aria-current={selected.id === section.id ? 'page' : undefined}
            onClick={() => { setActive(section.id); setNotice(''); setEditing(null); }}>
            {section.label}
          </button>
        ))}
      </nav>
      {selected.id === 'types' || selected.id === 'positions' || selected.id === 'committees' ? (
        <OrganizationCatalogue key={selected.id} kind={selected.id} accessToken={accessToken} permissions={permissions} />
      ) : selected.id === 'memberships' || selected.id === 'assignments' ? (
        <OrganizationTerms key={selected.id} kind={selected.id} accessToken={accessToken} permissions={permissions} />
      ) : <>
      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}
      {selected.id === 'units' && (permissions.includes('org.units:Create') || editing) && (
        <WorkspaceFormPanel title="Add organization unit" section="Units" brand="Organization" busy={saving} error={error} editing={Boolean(editing)} saved={revision} onClose={() => setEditing(null)}><form key={editing?.id ?? 'new'} className="governance-form" onSubmit={(event) => void submit(event)}>
          <h3>{editing ? 'Edit organization unit' : 'Add organization unit'}</h3>
          <label className="governance-field"><span>Code</span><input name="code" defaultValue={editing?.code} maxLength={50} required /></label>
          <label className="governance-field"><span>Name</span><input name="name" defaultValue={editing?.name} required /></label>
          <label className="governance-field"><span>Name (Amharic)</span><input name="nameAm" defaultValue={editing?.nameAm ?? ''} /></label>
          <label className="governance-field"><span>Description</span><input name="description" maxLength={1000} defaultValue={String(editing?.description ?? '')} /></label>
          <label className="governance-field">
            <span>Unit type</span>
            {lookups.types?.length ? (
              <select name="organizationTypeId" required defaultValue={editing?.organizationTypeId ?? ''} disabled={Boolean(editing)}>
                <option value="" disabled>Select a type</option>
                {lookups.types.filter((type) => type.isActive).map((type) => (
                  <option key={type.id} value={type.id}>{type.code} · {type.name}</option>
                ))}
              </select>
            ) : <input name="organizationTypeId" placeholder="Type ID" defaultValue={editing?.organizationTypeId ?? ''} readOnly={Boolean(editing)} required />}
          </label>
          <label className="governance-field">
            <span>Parent unit</span>
            <select name="parentId" defaultValue={editing?.parentId ?? ''}>
              <option value="">No parent</option>
              {(lookups.units ?? rows).filter((unit) => {
                const type = lookups.types?.find((entry) => entry.id === unit.organizationTypeId);
                return unit.isActive && unit.id !== editing?.id && !type?.isLeafOnly && String(type?.code).toLowerCase() !== 'department';
              }).map((unit) => (
                <option key={unit.id} value={unit.id}>{unit.code} · {unit.name}</option>
              ))}
            </select>
          </label>
          <label className="governance-field"><span>Sort order</span><input name="sortOrder" type="number" defaultValue={Number(editing?.sortOrder ?? 0)} required /></label>
          <button className="governance-primary" type="submit" disabled={saving}>{saving ? 'Saving…' : editing ? 'Save changes' : 'Create unit'}</button>
          {editing && <button type="button" className="governance-action" onClick={() => setEditing(null)}>Cancel</button>}
        </form></WorkspaceFormPanel>
      )}
      <>
        {loading ? <p role="status">Loading…</p> : (
          <RecordTable key={selected.id} sortable={selected.id !== 'units'}><table className="governance-table">
            <thead><tr>{selected.columns.map((column) => <th key={column}>{labels[column] ?? column}</th>)}
              {canChangeStatus && <th>Actions</th>}
            </tr></thead>
            <tbody>
              {rows.map((item) => (
                <tr key={item.id}>
                  {selected.columns.map((column) => (
                    <td key={column} style={selected.id === 'units' && column === 'name'
                      ? { paddingInlineStart: `${1 + depthOf(item, rows) * 1.25}rem` } : undefined}>
                      {display(column, item)}
                    </td>
                  ))}
                  {canChangeStatus && (
                    <td>
                      {selected.id === 'units' && item.isActive && <button className="governance-action" type="button"
                        onClick={() => { setEditing(item); setError(''); setNotice(''); }}>Edit</button>}
                      <button className="governance-action" type="button" disabled={saving}
                        onClick={() => void changeStatus(item)}>{item.isActive ? 'Deactivate' : 'Reactivate'}</button>
                    </td>
                  )}
                </tr>
              ))}
              {!rows.length && <tr><td className="governance-empty" colSpan={selected.columns.length}>No records found.</td></tr>}
            </tbody>
          </table></RecordTable>
        )}
      </>
      </>}
    </div>
  );
}
