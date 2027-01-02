import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { deleteParishData, getParishData, saveParishData } from '../../api';
import { useTranslation } from '../../i18n';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import {
  RELATIONSHIP_OPTIONS,
  initials,
  memberLocationText,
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
  const { t } = useTranslation();
  const form = t.parish.households.form;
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
      setError(form.errorName);
      return;
    }
    if (household && !number.trim()) {
      setError(form.errorNumber);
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
        onSaved(form.saved);
      } else {
        await saveParishData('households', 'POST', body, accessToken);
        onSaved(form.registered);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : form.saveFailed);
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Households"
      mode={household ? 'edit' : 'new'}
      size={household ? 'medium' : 'form'}
      title={household ? form.editTitle : form.registerTitle}
      description={household ? form.editDescription(household.householdNumber, household.name) : form.registerDescription}
      contextDescription={form.context}
      navSections={[form.sectionTitle]}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field">
          <span>{form.numberLabel}{household ? form.numberRequiredSuffix : ` (${form.numberPlaceholderNew})`}</span>
          <input
            name="householdNumber"
            value={number}
            onChange={(event) => setNumber(event.target.value)}
            maxLength={50}
            required={Boolean(household)}
            placeholder={household ? form.numberPlaceholderEdit : form.numberPlaceholderNew}
          />
        </label>
        <label className="governance-field">
          <span>{form.nameLabel} *</span>
          <input name="name" defaultValue={household?.name ?? ''} maxLength={200} required placeholder={form.namePlaceholder} />
        </label>
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={head}
            onChange={setHead}
            label={form.headLabel}
            placeholder={form.headPlaceholder}
            hint={form.headHint}
          />
        </div>
        <label className="governance-field">
          <span>{t.parish.fields.address}</span>
          <input name="address" defaultValue={household?.address ?? ''} maxLength={500} placeholder={form.addressPlaceholder} />
        </label>
        <label className="governance-field">
          <span>{t.parish.fields.phone}</span>
          <input name="phone" type="tel" defaultValue={household?.phone ?? ''} maxLength={50} />
        </label>
        <label className="governance-field">
          <span>{t.parish.fields.city}</span>
          <input name="city" defaultValue={household?.city ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>{t.parish.fields.subCity}</span>
          <input name="subCity" defaultValue={household?.subCity ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>{t.parish.fields.kebele}</span>
          <input name="kebele" defaultValue={household?.kebele ?? ''} maxLength={100} />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? t.parish.common.saving : household ? form.save : form.register}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>{t.parish.common.cancel}</button>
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
  const { t } = useTranslation();
  const detail = t.parish.households.detail;
  const labels = t.parish.labels;
  const [detailData, setDetailData] = useState<HouseholdDetailResponse | null>(null);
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
      .then((result) => { if (active) setDetailData(result); })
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
      setError(e instanceof Error ? e.message : detail.errorGeneric);
    } finally {
      setBusy(false);
    }
  }

  function addMember(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    if (!newMember) {
      setError(detail.errorChooseMember);
      return;
    }
    void mutate(async () => {
      await saveParishData(`households/${householdId}/members`, 'POST', {
        personId: newMember.personId,
        relationship,
      }, accessToken);
      setNewMember(null);
      setRelationship('Other');
    }, detail.added);
  }

  function setHead(member: HouseholdMemberSummary) {
    if (!detailData) return;
    const household = detailData.household;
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
    }, detail.nowHead(member.fullName));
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
    }, detail.relationshipUpdated);
  }

  function removeMember(member: HouseholdMemberSummary) {
    void mutate(async () => {
      await deleteParishData(`households/${householdId}/members/${member.id}`, accessToken);
      setRemoving(null);
    }, detail.removedNotice(member.fullName));
  }

  const household = detailData?.household;

  return (
    <ParishDialog
      title={household ? household.name : detail.titleFallback}
      eyebrow={household ? detail.eyebrow(household.householdNumber) : detail.titleFallback}
      description={household
        ? [household.headName ? detail.headPrefix(household.headName) : detail.noHead, memberLocationText(household), household.phone]
          .filter((part) => part && part !== '—').join(' · ')
        : undefined}
      size="wide"
      onClose={() => { if (!busy) onClose(); }}
      busy={busy}
      error={error}
      footer={(
        <div className="pp-dialog-footer-actions">
          <button type="button" className="governance-primary" onClick={onClose}>{detail.close}</button>
        </div>
      )}
    >
      {loading && !detailData ? (
        <p className="pp-state" role="status">{detail.loading}</p>
      ) : !detailData || !household ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error || detail.loadFailed}</p>
          <button type="button" className="governance-action" onClick={() => setRevision((value) => value + 1)}>{t.parish.common.tryAgain}</button>
        </div>
      ) : (
        <>
          <dl className="pp-detail-grid">
            <div className="pp-detail"><dt>{detail.number}</dt><dd>{household.householdNumber}</dd></div>
            <div className="pp-detail"><dt>{detail.head}</dt><dd>{household.headName ?? t.parish.common.notAssigned}</dd></div>
            <div className="pp-detail"><dt>{t.parish.fields.phone}</dt><dd>{household.phone ?? '—'}</dd></div>
            <div className="pp-detail"><dt>{t.parish.fields.address}</dt><dd>{memberLocationText(household)}</dd></div>
            <div className="pp-detail"><dt>{detail.status}</dt><dd>{household.isActive ? labels.status.Active : labels.status.Inactive}</dd></div>
          </dl>

          <h4 className="pp-subheading">{detail.roster(String(detailData.members.length))}</h4>
          {detailData.members.length === 0 ? (
            <p className="governance-muted">{detail.rosterEmpty}</p>
          ) : (
            <ul className="pp-roster pp-roster-manage">
              {detailData.members.map((member) => (
                <li key={member.id}>
                  <span className="pp-avatar" aria-hidden="true">{initials(member.fullName)}</span>
                  <div className="pp-roster-main">
                    <strong>{member.fullName}{member.isHead ? <span className="pp-badge">{detail.headBadge}</span> : null}</strong>
                    <small>
                      {member.memberNumber ? `${member.memberNumber} · ` : ''}
                      {member.membershipStatus ? labels.status[statusLabel(member.membershipStatus) as keyof typeof labels.status] ?? statusLabel(member.membershipStatus) : detail.noMembership}
                      {member.phone ? ` · ${member.phone}` : ''}
                    </small>
                  </div>
                  {canEdit ? (
                    <div className="pp-roster-actions">
                      {!member.isHead ? (
                        <button type="button" className="governance-action" disabled={busy} onClick={() => setHead(member)}>{detail.setAsHead}</button>
                      ) : null}
                      <label className="pp-inline-select">
                        <span className="sr-only">{detail.relationshipSr(member.fullName)}</span>
                        <select
                          value={relationshipDraft[member.id] ?? member.relationship}
                          disabled={busy}
                          onChange={(event) => setRelationshipDraft((draft) => ({ ...draft, [member.id]: event.target.value as HouseholdRelationship }))}
                        >
                          {RELATIONSHIP_OPTIONS.map((option) => <option key={option} value={option}>{labels.relationship[option as keyof typeof labels.relationship]}</option>)}
                        </select>
                      </label>
                      <button
                        type="button"
                        className="governance-action"
                        disabled={busy || (relationshipDraft[member.id] ?? member.relationship) === member.relationship}
                        onClick={() => updateRelationship(member)}
                      >
                        {detail.update}
                      </button>
                      <button type="button" className="governance-action is-destructive" disabled={busy} onClick={() => setRemoving(member)}>{detail.remove}</button>
                    </div>
                  ) : null}
                </li>
              ))}
            </ul>
          )}

          {removing ? (
            <div className="pp-confirm" role="alertdialog" aria-label={detail.confirmLabel}>
              <p>{detail.confirmRemove(removing.fullName)}</p>
              <div className="pp-actions">
                <button type="button" className="governance-primary" disabled={busy} onClick={() => removeMember(removing)}>{detail.removeMember}</button>
                <button type="button" className="governance-action" disabled={busy} onClick={() => setRemoving(null)}>{detail.keepMember}</button>
              </div>
            </div>
          ) : null}

          {canCreate ? (
            <form className="pp-roster-add" onSubmit={addMember}>
              <h4 className="pp-subheading">{detail.addHeading}</h4>
              <div className="pp-grid-2 pp-roster-add-fields">
                <MemberPicker
                  accessToken={accessToken}
                  value={newMember}
                  onChange={setNewMember}
                  label={t.parish.fields.member}
                  placeholder={t.parish.fields.memberSearch}
                  hint={detail.memberHint}
                />
                <label className="governance-field">
                  <span>{t.parish.fields.relationship}</span>
                  <select value={relationship} onChange={(event) => setRelationship(event.target.value as HouseholdRelationship)}>
                    {RELATIONSHIP_OPTIONS.map((option) => <option key={option} value={option}>{labels.relationship[option as keyof typeof labels.relationship]}</option>)}
                  </select>
                </label>
              </div>
              <div className="pp-actions">
                <button type="submit" className="governance-primary" disabled={busy || !newMember}>{detail.addMember}</button>
              </div>
            </form>
          ) : null}
        </>
      )}
    </ParishDialog>
  );
}

export function ParishHouseholds({ accessToken, permissions, revision, initialFilter, onSaved }: Props) {
  const { t } = useTranslation();
  const copy = t.parish.households;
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
      <section className="pp-stats pp-stats-compact" aria-label={copy.figuresLabel}>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.title}</span>
          <strong>{loading && households.length === 0 ? '—' : households.length}</strong>
          <small>{copy.activeCount(String(activeCount))}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.withoutHead}</span>
          <strong>{loading && households.length === 0 ? '—' : withoutHead}</strong>
          <small>{copy.withoutHeadHint}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.rosterMembers}</span>
          <strong>{households.reduce((sum, household) => sum + household.memberCount, 0)}</strong>
          <small>{copy.acrossAll}</small>
        </article>
      </section>

      <div className="pp-toolbar">
        <div className="pp-toolbar-main">
          <label className="pp-search">
            <span className="sr-only">{copy.searchLabel}</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder={copy.searchPlaceholder}
            />
          </label>
          <label className="pp-filter">
            <span>{t.parish.fields.status}</span>
            <select value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}>
              <option value="all">{copy.all}</option>
              <option value="active">{t.parish.labels.status.Active}</option>
              <option value="inactive">{t.parish.labels.status.Inactive}</option>
            </select>
          </label>
        </div>
        <div className="pp-toolbar-actions">
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setFormTarget({ household: null })}>
              <span aria-hidden="true">+</span> {copy.register}
            </button>
          ) : null}
        </div>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>{t.parish.common.tryAgain}</button>
        </div>
      ) : null}

      <div className="governance-table-wrap">
        <table className="governance-table pp-table">
          <thead>
            <tr>
              <th scope="col">{copy.columns.number}</th>
              <th scope="col">{copy.columns.name}</th>
              <th scope="col">{copy.columns.head}</th>
              <th scope="col">{copy.columns.location}</th>
              <th scope="col">{copy.columns.members}</th>
              <th scope="col">{copy.columns.actions}</th>
            </tr>
          </thead>
          <tbody>
            {loading && households.length === 0 ? (
              <tr><td className="governance-empty" colSpan={6} role="status">{copy.loading}</td></tr>
            ) : null}
            {!loading && filtered.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {households.length === 0
                    ? `${copy.empty}${canCreate ? copy.emptyHint : ''}`
                    : copy.noMatch}
                </td>
              </tr>
            ) : null}
            {filtered.map((household) => (
              <tr key={household.id}>
                <td className="pp-mono">{household.householdNumber}</td>
                <td>
                  <button type="button" className="pp-link-button" onClick={() => setDetailId(household.id)}>{household.name}</button>
                </td>
                <td>{household.headName ?? <span className="governance-muted">{t.parish.common.notAssigned}</span>}</td>
                <td>{memberLocationText(household)}</td>
                <td>{household.memberCount}</td>
                <td className="pp-actions-cell">
                  <RowMenu
                    label={copy.actionsFor(household.name)}
                    items={[
                      { label: copy.openRoster, onClick: () => setDetailId(household.id) },
                      ...(canEdit ? [{ label: copy.edit, onClick: () => setFormTarget({ household }) }] : []),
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
