import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { deleteParishData, getParishData, saveParishData } from '../../api';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import {
  RELATIONSHIP_OPTIONS,
  initials,
  memberLocationText,
  relationshipLabel,
  statusLabel,
} from './helpers';
import { MemberPicker, type PickedPerson } from './MemberPicker';
import { ParishDialog } from './ParishDialog';
import { RowMenu } from './RowMenu';
import type { HouseholdDetailResponse, HouseholdMemberSummary, HouseholdRelationship, HouseholdSummary } from './types';

type Props = {
  accessToken: string;
  permissions: string[];
  revision: number;
  initialFilter?: string | null;
  onSaved: (notice: string) => void;
};

function HouseholdFormDialog({ accessToken, household, onClose, onSaved }: {
  accessToken: string;
  household: HouseholdSummary | null;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [head, setHead] = useState<PickedPerson | null>(
    household?.headOfHouseholdPersonId && household.headName
      ? { personId: household.headOfHouseholdPersonId, label: household.headName }
      : null,
  );
  const [number, setNumber] = useState(household?.householdNumber ?? '');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    if (!value('name')) {
      setError('Enter the household name.');
      return;
    }
    if (household && !number.trim()) {
      setError('Enter the household number.');
      return;
    }
    const body = {
      householdNumber: number.trim() || null,
      name: value('name'),
      headOfHouseholdPersonId: head?.personId ?? null,
      address: value('address') || null,
      city: value('city') || null,
      subCity: value('subCity') || null,
      kebele: value('kebele') || null,
      phone: value('phone') || null,
    };
    setBusy(true);
    setError('');
    try {
      if (household) {
        await saveParishData(`households/${household.id}`, 'PUT', body, accessToken);
        onSaved('Household updated.');
      } else {
        await saveParishData('households', 'POST', body, accessToken);
        onSaved('Household registered.');
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to save the household.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Households"
      mode={household ? 'edit' : 'new'}
      size={household ? 'medium' : 'form'}
      title={household ? 'Edit household' : 'Register household'}
      description={household ? `Update ${household.householdNumber} — ${household.name}.` : 'Create a household record and optionally assign its head.'}
      contextDescription="Households group related parishioners; members are linked from their existing person records."
      navSections={['Household details']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field">
          <span>Household number {household ? '*' : '(blank = auto)'}</span>
          <input
            name="householdNumber"
            value={number}
            onChange={(event) => setNumber(event.target.value)}
            maxLength={50}
            required={Boolean(household)}
            placeholder={household ? 'Enter household number' : 'Leave blank to generate'}
          />
        </label>
        <label className="governance-field">
          <span>Household name *</span>
          <input name="name" defaultValue={household?.name ?? ''} maxLength={200} required placeholder="e.g. Tadesse household" />
        </label>
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={head}
            onChange={setHead}
            label="Head of household"
            placeholder="Search a member by name, member number or phone"
            hint="The head is a reference to an existing person record."
          />
        </div>
        <label className="governance-field">
          <span>Address</span>
          <input name="address" defaultValue={household?.address ?? ''} maxLength={500} placeholder="Street address" />
        </label>
        <label className="governance-field">
          <span>Phone</span>
          <input name="phone" type="tel" defaultValue={household?.phone ?? ''} maxLength={50} />
        </label>
        <label className="governance-field">
          <span>City (ከተማ)</span>
          <input name="city" defaultValue={household?.city ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Sub-city (ክ/ከተማ)</span>
          <input name="subCity" defaultValue={household?.subCity ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Kebele (ቀበሌ)</span>
          <input name="kebele" defaultValue={household?.kebele ?? ''} maxLength={100} />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : household ? 'Save household' : 'Register household'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

function HouseholdDetailDialog({ accessToken, householdId, canEdit, canCreate, onClose, onSaved }: {
  accessToken: string;
  householdId: string;
  canEdit: boolean;
  canCreate: boolean;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [detail, setDetail] = useState<HouseholdDetailResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const [newMember, setNewMember] = useState<PickedPerson | null>(null);
  const [relationship, setRelationship] = useState<HouseholdRelationship>('Other');
  const [removing, setRemoving] = useState<HouseholdMemberSummary | null>(null);
  const [relationshipDraft, setRelationshipDraft] = useState<Record<string, HouseholdRelationship>>({});

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<HouseholdDetailResponse>(`households/${householdId}`, accessToken)
      .then((result) => { if (active) setDetail(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, householdId]);

  useEffect(() => load(), [load, revision]);

  async function mutate(action: () => Promise<void>, notice: string) {
    setBusy(true);
    setError('');
    try {
      await action();
      onSaved(notice);
      setRevision((value) => value + 1);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to complete the action.');
    } finally {
      setBusy(false);
    }
  }

  function addMember(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    if (!newMember) {
      setError('Choose the member to add to this household.');
      return;
    }
    void mutate(async () => {
      await saveParishData(`households/${householdId}/members`, 'POST', {
        personId: newMember.personId,
        relationship,
      }, accessToken);
      setNewMember(null);
      setRelationship('Other');
    }, 'Member added to the household.');
  }

  function setHead(member: HouseholdMemberSummary) {
    if (!detail) return;
    const household = detail.household;
    void mutate(async () => {
      await saveParishData(`households/${household.id}`, 'PUT', {
        householdNumber: household.householdNumber,
        name: household.name,
        headOfHouseholdPersonId: member.personId,
        address: household.address,
        city: household.city,
        subCity: household.subCity,
        kebele: household.kebele,
        phone: household.phone,
      }, accessToken);
    }, `${member.fullName} is now the head of this household.`);
  }

  function updateRelationship(member: HouseholdMemberSummary) {
    const next = relationshipDraft[member.id] ?? member.relationship;
    if (next === member.relationship) return;
    void mutate(async () => {
      await saveParishData(`households/${householdId}/members/${member.id}`, 'PUT', { relationship: next }, accessToken);
      setRelationshipDraft((draft) => {
        const copy = { ...draft };
        delete copy[member.id];
        return copy;
      });
    }, 'Relationship updated.');
  }

  function removeMember(member: HouseholdMemberSummary) {
    void mutate(async () => {
      await deleteParishData(`households/${householdId}/members/${member.id}`, accessToken);
      setRemoving(null);
    }, `${member.fullName} removed from the household. Membership and history are preserved.`);
  }

  const household = detail?.household;

  return (
    <ParishDialog
      title={household ? household.name : 'Household'}
      eyebrow={household ? `Household · ${household.householdNumber}` : 'Household'}
      description={household
        ? [household.headName ? `Head: ${household.headName}` : 'No head assigned', memberLocationText(household), household.phone]
          .filter((part) => part && part !== '—').join(' · ')
        : undefined}
      size="wide"
      onClose={() => { if (!busy) onClose(); }}
      busy={busy}
      error={error}
      footer={(
        <div className="pp-dialog-footer-actions">
          <button type="button" className="governance-primary" onClick={onClose}>Close household</button>
        </div>
      )}
    >
      {loading && !detail ? (
        <p className="pp-state" role="status">Loading the household…</p>
      ) : !detail || !household ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error || 'This household could not be loaded.'}</p>
          <button type="button" className="governance-action" onClick={() => setRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : (
        <>
          <dl className="pp-detail-grid">
            <div className="pp-detail"><dt>Household number</dt><dd>{household.householdNumber}</dd></div>
            <div className="pp-detail"><dt>Head of household</dt><dd>{household.headName ?? 'Not assigned'}</dd></div>
            <div className="pp-detail"><dt>Phone</dt><dd>{household.phone ?? '—'}</dd></div>
            <div className="pp-detail"><dt>Address</dt><dd>{memberLocationText(household)}</dd></div>
            <div className="pp-detail"><dt>Status</dt><dd>{household.isActive ? 'Active' : 'Inactive'}</dd></div>
          </dl>

          <h4 className="pp-subheading">Household roster ({detail.members.length})</h4>
          {detail.members.length === 0 ? (
            <p className="governance-muted">No members are linked to this household yet.</p>
          ) : (
            <ul className="pp-roster pp-roster-manage">
              {detail.members.map((member) => (
                <li key={member.id}>
                  <span className="pp-avatar" aria-hidden="true">{initials(member.fullName)}</span>
                  <div className="pp-roster-main">
                    <strong>{member.fullName}{member.isHead ? <span className="pp-badge">Head</span> : null}</strong>
                    <small>
                      {member.memberNumber ? `${member.memberNumber} · ` : ''}
                      {member.membershipStatus ? statusLabel(member.membershipStatus) : 'No membership record'}
                      {member.phone ? ` · ${member.phone}` : ''}
                    </small>
                  </div>
                  {canEdit ? (
                    <div className="pp-roster-actions">
                      {!member.isHead ? (
                        <button type="button" className="governance-action" disabled={busy} onClick={() => setHead(member)}>Set as head</button>
                      ) : null}
                      <label className="pp-inline-select">
                        <span className="sr-only">Relationship of {member.fullName}</span>
                        <select
                          value={relationshipDraft[member.id] ?? member.relationship}
                          disabled={busy}
                          onChange={(event) => setRelationshipDraft((draft) => ({ ...draft, [member.id]: event.target.value as HouseholdRelationship }))}
                        >
                          {RELATIONSHIP_OPTIONS.map((option) => <option key={option} value={option}>{relationshipLabel(option)}</option>)}
                        </select>
                      </label>
                      <button
                        type="button"
                        className="governance-action"
                        disabled={busy || (relationshipDraft[member.id] ?? member.relationship) === member.relationship}
                        onClick={() => updateRelationship(member)}
                      >
                        Update
                      </button>
                      <button type="button" className="governance-action is-destructive" disabled={busy} onClick={() => setRemoving(member)}>Remove</button>
                    </div>
                  ) : null}
                </li>
              ))}
            </ul>
          )}

          {removing ? (
            <div className="pp-confirm" role="alertdialog" aria-label="Confirm removing household member">
              <p>
                Remove <strong>{removing.fullName}</strong> from this household? Their parish membership, status history and
                sacramental records are preserved.
              </p>
              <div className="pp-actions">
                <button type="button" className="governance-primary" disabled={busy} onClick={() => removeMember(removing)}>Remove member</button>
                <button type="button" className="governance-action" disabled={busy} onClick={() => setRemoving(null)}>Keep member</button>
              </div>
            </div>
          ) : null}

          {canCreate ? (
            <form className="pp-roster-add" onSubmit={addMember}>
              <h4 className="pp-subheading">Add a member to this household</h4>
              <div className="pp-grid-2 pp-roster-add-fields">
                <MemberPicker
                  accessToken={accessToken}
                  value={newMember}
                  onChange={setNewMember}
                  label="Member"
                  placeholder="Search a member by name, member number or phone"
                  hint="Only existing members of the parish can be added."
                />
                <label className="governance-field">
                  <span>Relationship</span>
                  <select value={relationship} onChange={(event) => setRelationship(event.target.value as HouseholdRelationship)}>
                    {RELATIONSHIP_OPTIONS.map((option) => <option key={option} value={option}>{option}</option>)}
                  </select>
                </label>
              </div>
              <div className="pp-actions">
                <button type="submit" className="governance-primary" disabled={busy || !newMember}>Add member</button>
              </div>
            </form>
          ) : null}
        </>
      )}
    </ParishDialog>
  );
}

export function ParishHouseholds({ accessToken, permissions, revision, initialFilter, onSaved }: Props) {
  const canCreate = permissions.includes('registry.households:Create');
  const canEdit = permissions.includes('registry.households:Edit');

  const [households, setHouseholds] = useState<HouseholdSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [localRevision, setLocalRevision] = useState(0);
  const [formTarget, setFormTarget] = useState<{ household: HouseholdSummary | null } | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [pendingDetailId, setPendingDetailId] = useState<string | null>(
    initialFilter && /^[0-9a-f-]{36}$/i.test(initialFilter) ? initialFilter : null,
  );

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<HouseholdSummary[]>('households', accessToken)
      .then((rows) => { if (active) setHouseholds(rows); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  useEffect(() => load(), [load, revision, localRevision]);

  useEffect(() => {
    if (pendingDetailId) {
      setDetailId(pendingDetailId);
      setPendingDetailId(null);
    }
  }, [pendingDetailId]);

  function handleSaved(notice: string) {
    onSaved(notice);
    setLocalRevision((value) => value + 1);
  }

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    return households.filter((household) => {
      if (statusFilter === 'active' && !household.isActive) return false;
      if (statusFilter === 'inactive' && household.isActive) return false;
      if (!term) return true;
      return [household.householdNumber, household.name, household.headName, household.phone, household.city, household.subCity, household.kebele, household.address]
        .some((value) => value && value.toLowerCase().includes(term));
    });
  }, [households, search, statusFilter]);

  const activeCount = households.filter((household) => household.isActive).length;
  const withoutHead = households.filter((household) => household.isActive && !household.headOfHouseholdPersonId).length;

  return (
    <div className="pp-section">
      <section className="pp-stats pp-stats-compact" aria-label="Household figures">
        <article className="pp-stat">
          <span className="pp-stat-label">Households</span>
          <strong>{loading && households.length === 0 ? '—' : households.length}</strong>
          <small>{activeCount} active</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">Without a head</span>
          <strong>{loading && households.length === 0 ? '—' : withoutHead}</strong>
          <small>active households to assign</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">Members on rosters</span>
          <strong>{households.reduce((sum, household) => sum + household.memberCount, 0)}</strong>
          <small>across all households</small>
        </article>
      </section>

      <div className="pp-toolbar">
        <div className="pp-toolbar-main">
          <label className="pp-search">
            <span className="sr-only">Search households</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search by household number, name, head or phone"
            />
          </label>
          <label className="pp-filter">
            <span>Status</span>
            <select value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}>
              <option value="all">All households</option>
              <option value="active">Active</option>
              <option value="inactive">Inactive</option>
            </select>
          </label>
        </div>
        <div className="pp-toolbar-actions">
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setFormTarget({ household: null })}>
              <span aria-hidden="true">+</span> Register household
            </button>
          ) : null}
        </div>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : null}

      <div className="governance-table-wrap">
        <table className="governance-table pp-table">
          <thead>
            <tr>
              <th scope="col">Household #</th>
              <th scope="col">Name</th>
              <th scope="col">Head of household</th>
              <th scope="col">Location</th>
              <th scope="col">Members</th>
              <th scope="col">Actions</th>
            </tr>
          </thead>
          <tbody>
            {loading && households.length === 0 ? (
              <tr><td className="governance-empty" colSpan={6} role="status">Loading households…</td></tr>
            ) : null}
            {!loading && filtered.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {households.length === 0
                    ? `No households registered yet.${canCreate ? ' Use “Register household” to add the first one.' : ''}`
                    : 'No households match this search.'}
                </td>
              </tr>
            ) : null}
            {filtered.map((household) => (
              <tr key={household.id}>
                <td className="pp-mono">{household.householdNumber}</td>
                <td>
                  <button type="button" className="pp-link-button" onClick={() => setDetailId(household.id)}>{household.name}</button>
                </td>
                <td>{household.headName ?? <span className="governance-muted">Not assigned</span>}</td>
                <td>{memberLocationText(household)}</td>
                <td>{household.memberCount}</td>
                <td className="pp-actions-cell">
                  <RowMenu
                    label={`Actions for household ${household.name}`}
                    items={[
                      { label: 'Open household roster', onClick: () => setDetailId(household.id) },
                      ...(canEdit ? [{ label: 'Edit household', onClick: () => setFormTarget({ household }) }] : []),
                    ]}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {formTarget ? (
        <HouseholdFormDialog
          accessToken={accessToken}
          household={formTarget.household}
          onClose={() => setFormTarget(null)}
          onSaved={(notice) => { setFormTarget(null); handleSaved(notice); }}
        />
      ) : null}

      {detailId ? (
        <HouseholdDetailDialog
          accessToken={accessToken}
          householdId={detailId}
          canEdit={canEdit}
          canCreate={canCreate}
          onClose={() => setDetailId(null)}
          onSaved={handleSaved}
        />
      ) : null}
    </div>
  );
}
