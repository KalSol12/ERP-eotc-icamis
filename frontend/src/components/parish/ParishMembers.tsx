import { useCallback, useEffect, useRef, useState } from 'react';
import { deleteParishData, getOrganizationData, getParishData } from '../../api';
import { useTranslation } from '../../i18n';
import {
  AGE_GROUP_OPTIONS,
  formatDate,
  initials,
  statusLabel,
  useDebouncedValue,
} from './helpers';
import { ChangeStatusDialog, EditMembershipDialog, type MembershipTarget } from './MembershipDialogs';
import { MemberRegistrationDialog } from './MemberRegistrationDialog';
import { AssignConfessorDialog } from './ProfileDialogs';
import { ParishDialog } from './ParishDialog';
import { ParishMemberProfile } from './ParishMemberProfile';
import { RowMenu, type RowMenuItem } from './RowMenu';
import type {
  HouseholdSummary,
  MemberDirectoryItem,
  MemberDirectoryPage,
  OrganizationUnitRow,
  SectionId,
} from './types';

type Props = {
  accessToken: string;
  permissions: string[];
  revision: number;
  initialFilter?: string | null;
  focusMembershipId?: string | null;
  autoOpenRegister?: boolean;
  onFocusHandled?: () => void;
  onRegisterHandled?: () => void;
  onSaved: (notice: string) => void;
  onNavigate: (section: SectionId, filter?: string) => void;
};

const PAGE_SIZES = [10, 25, 50];

export function ParishMembers({
  accessToken, permissions, revision, initialFilter, focusMembershipId, autoOpenRegister,
  onFocusHandled, onRegisterHandled, onSaved, onNavigate,
}: Props) {
  const { t } = useTranslation();
  const copy = t.parish.members;
  const labels = t.parish.labels;
  const canCreate = permissions.includes('registry.memberships:Create');
  const canEdit = permissions.includes('registry.memberships:Edit');
  const canDelete = permissions.includes('registry.memberships:Delete');

  const [searchInput, setSearchInput] = useState('');
  const search = useDebouncedValue(searchInput, 300);
  const [statusFilter, setStatusFilter] = useState('all');
  const [genderFilter, setGenderFilter] = useState('all');
  const [ageGroupFilter, setAgeGroupFilter] = useState('all');
  const [unitFilter, setUnitFilter] = useState('all');
  const [householdFilter, setHouseholdFilter] = useState(initialFilter === 'household:none' ? 'none' : 'all');
  const [sort, setSort] = useState('memberNumber');
  const [direction, setDirection] = useState<'asc' | 'desc'>('asc');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);

  const [data, setData] = useState<MemberDirectoryPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [localRevision, setLocalRevision] = useState(0);
  const [units, setUnits] = useState<OrganizationUnitRow[]>([]);
  const [households, setHouseholds] = useState<HouseholdSummary[]>([]);

  const [registerOpen, setRegisterOpen] = useState(false);
  const [profileId, setProfileId] = useState<string | null>(null);
  const [editing, setEditing] = useState<MemberDirectoryItem | null>(null);
  const [statusTarget, setStatusTarget] = useState<MembershipTarget | null>(null);
  const [confessorTarget, setConfessorTarget] = useState<MemberDirectoryItem | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<MemberDirectoryItem | null>(null);
  const [deleteBusy, setDeleteBusy] = useState(false);
  const [deleteError, setDeleteError] = useState('');
  const focusHandled = useRef<string | null>(null);

  const reload = useCallback(() => setLocalRevision((value) => value + 1), []);

  useEffect(() => {
    let active = true;
    void getOrganizationData<OrganizationUnitRow[]>('units', accessToken)
      .then((rows) => { if (active) setUnits(rows); })
      .catch(() => {});
    void getParishData<HouseholdSummary[]>('households', accessToken)
      .then((rows) => { if (active) setHouseholds(rows); })
      .catch(() => {});
    return () => { active = false; };
  }, [accessToken, localRevision]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    const params = new URLSearchParams();
    if (search.trim()) params.set('search', search.trim());
    if (statusFilter !== 'all') params.set('status', statusFilter);
    if (genderFilter !== 'all') params.set('gender', genderFilter);
    if (ageGroupFilter !== 'all') params.set('ageGroup', ageGroupFilter);
    if (unitFilter !== 'all') params.set('unitId', unitFilter);
    if (householdFilter === 'none') params.set('household', 'none');
    else if (householdFilter !== 'all') params.set('household', householdFilter);
    params.set('sort', sort);
    params.set('direction', direction);
    params.set('page', String(page));
    params.set('pageSize', String(pageSize));
    void getParishData<MemberDirectoryPage>(`members?${params.toString()}`, accessToken)
      .then((result) => { if (active) setData(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, search, statusFilter, genderFilter, ageGroupFilter, unitFilter, householdFilter, sort, direction, page, pageSize, revision, localRevision]);

  useEffect(() => {
    if (initialFilter === 'household:none') {
      setHouseholdFilter('none');
      setPage(1);
    }
  }, [initialFilter]);

  useEffect(() => {
    if (focusMembershipId && focusHandled.current !== focusMembershipId) {
      focusHandled.current = focusMembershipId;
      setProfileId(focusMembershipId);
      onFocusHandled?.();
    }
  }, [focusMembershipId, onFocusHandled]);

  useEffect(() => {
    if (autoOpenRegister) {
      if (canCreate) setRegisterOpen(true);
      onRegisterHandled?.();
    }
  }, [autoOpenRegister, canCreate, onRegisterHandled]);

  function changeFilter(setter: (value: string) => void, value: string) {
    setter(value);
    setPage(1);
  }

  function clearFilters() {
    setSearchInput('');
    setStatusFilter('all');
    setGenderFilter('all');
    setAgeGroupFilter('all');
    setUnitFilter('all');
    setHouseholdFilter('all');
    setPage(1);
  }

  function handleSaved(notice: string) {
    onSaved(notice);
    reload();
  }

  function rowActions(item: MemberDirectoryItem): RowMenuItem[] {
    const actions: RowMenuItem[] = [{ label: copy.openProfile, onClick: () => setProfileId(item.membershipId) }];
    if (canEdit) {
      actions.push(
        { label: copy.editMembership, onClick: () => setEditing(item) },
        {
          label: copy.changeStatus,
          onClick: () => setStatusTarget({ membershipId: item.membershipId, memberNumber: item.memberNumber, status: item.status, fullName: item.fullName }),
        },
        { label: copy.assignConfessor, onClick: () => setConfessorTarget(item) },
      );
    }
    if (canDelete) {
      actions.push({
        label: copy.deleteMember,
        danger: true,
        onClick: () => { setDeleteError(''); setDeleteTarget(item); },
      });
    }
    return actions;
  }

  async function confirmDeleteMember() {
    if (!deleteTarget || deleteBusy) return;
    setDeleteBusy(true);
    setDeleteError('');
    try {
      await deleteParishData(`members/${deleteTarget.membershipId}`, accessToken);
      const name = deleteTarget.fullName;
      setDeleteTarget(null);
      handleSaved(copy.deletedNotice(name));
    } catch (e) {
      setDeleteError(e instanceof Error ? e.message : copy.deleteFailed);
    } finally {
      setDeleteBusy(false);
    }
  }

  const filtersActive = Boolean(search.trim()) || statusFilter !== 'all' || genderFilter !== 'all'
    || ageGroupFilter !== 'all' || unitFilter !== 'all' || householdFilter !== 'all';

  const total = data?.total ?? 0;
  const items = data?.items ?? [];
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const startIndex = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const endIndex = Math.min(page * pageSize, total);

  return (
    <div className="pp-section">
      <div className="pp-toolbar">
        <div className="pp-toolbar-main">
          <label className="pp-search">
            <span className="sr-only">{copy.searchLabel}</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={searchInput}
              onChange={(event) => { setSearchInput(event.target.value); setPage(1); }}
              placeholder={copy.searchPlaceholder}
            />
          </label>
        </div>
        <div className="pp-toolbar-actions">
          {filtersActive ? <button type="button" className="governance-action" onClick={clearFilters}>{copy.clearFilters}</button> : null}
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setRegisterOpen(true)}>
              <span aria-hidden="true">+</span> {copy.registerMember}
            </button>
          ) : null}
        </div>
      </div>

      <div className="pp-filters" role="group" aria-label={copy.filtersLabel}>
        <label className="pp-filter">
          <span>{copy.status}</span>
          <select value={statusFilter} onChange={(event) => changeFilter(setStatusFilter, event.target.value)}>
            <option value="all">{copy.allStatuses}</option>
            <option value="Active">{labels.status.Active}</option>
            <option value="Inactive">{labels.status.Inactive}</option>
            <option value="Transferred">{labels.status.Transferred}</option>
            <option value="Deceased">{labels.status.Deceased}</option>
          </select>
        </label>
        <label className="pp-filter">
          <span>{copy.gender}</span>
          <select value={genderFilter} onChange={(event) => changeFilter(setGenderFilter, event.target.value)}>
            <option value="all">{copy.all}</option>
            <option value="Male">{labels.gender.Male}</option>
            <option value="Female">{labels.gender.Female}</option>
            <option value="Unknown">{copy.notRecorded}</option>
          </select>
        </label>
        <label className="pp-filter">
          <span>{copy.ageGroup}</span>
          <select value={ageGroupFilter} onChange={(event) => changeFilter(setAgeGroupFilter, event.target.value)}>
            <option value="all">{copy.allAges}</option>
            {AGE_GROUP_OPTIONS.map((option) => <option key={option.value} value={option.value}>{labels.ageGroup[option.value as keyof typeof labels.ageGroup]}</option>)}
          </select>
        </label>
        <label className="pp-filter">
          <span>{copy.organizationUnit}</span>
          <select value={unitFilter} onChange={(event) => changeFilter(setUnitFilter, event.target.value)}>
            <option value="all">{copy.allUnits}</option>
            {units.map((unit) => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
          </select>
        </label>
        <label className="pp-filter">
          <span>{copy.household}</span>
          <select value={householdFilter} onChange={(event) => changeFilter(setHouseholdFilter, event.target.value)}>
            <option value="all">{copy.allMembers}</option>
            <option value="none">{copy.withoutHousehold}</option>
            {households.map((household) => (
              <option key={household.id} value={household.id}>{household.householdNumber} — {household.name}</option>
            ))}
          </select>
        </label>
        <label className="pp-filter">
          <span>{copy.sortBy}</span>
          <select value={`${sort}:${direction}`} onChange={(event) => {
            const [nextSort, nextDirection] = event.target.value.split(':');
            setSort(nextSort);
            setDirection(nextDirection === 'desc' ? 'desc' : 'asc');
            setPage(1);
          }}>
            <option value="memberNumber:asc">{copy.sortMemberNumberAsc}</option>
            <option value="memberNumber:desc">{copy.sortMemberNumberDesc}</option>
            <option value="name:asc">{copy.sortNameAsc}</option>
            <option value="name:desc">{copy.sortNameDesc}</option>
            <option value="joinedDate:desc">{copy.sortNewestJoined}</option>
            <option value="joinedDate:asc">{copy.sortOldestJoined}</option>
            <option value="status:asc">{copy.sortStatus}</option>
          </select>
        </label>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={reload}>{t.parish.common.tryAgain}</button>
        </div>
      ) : null}

      <div className="governance-table-wrap">
        <table className="governance-table pp-table">
          <thead>
            <tr>
              <th scope="col">{copy.columnMember}</th>
              <th scope="col">{copy.columnMemberNumber}</th>
              <th scope="col">{copy.columnHousehold}</th>
              <th scope="col">{copy.columnStatus}</th>
              <th scope="col">{copy.columnJoined}</th>
              <th scope="col">{copy.columnActions}</th>
            </tr>
          </thead>
          <tbody>
            {loading && !data ? (
              <tr><td className="governance-empty" colSpan={6} role="status">{copy.loading}</td></tr>
            ) : null}
            {!loading && items.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {filtersActive ? (
                    <>
                      {copy.noMatch}{' '}
                      <button type="button" className="pp-link-button" onClick={clearFilters}>{copy.clearFilters}</button>
                    </>
                  ) : (
                    <>{copy.none}{canCreate ? copy.noneHint : ''}</>
                  )}
                </td>
              </tr>
            ) : null}
            {items.map((item) => (
              <tr key={item.membershipId}>
                <td>
                  <button type="button" className="pp-person-cell" onClick={() => setProfileId(item.membershipId)}>
                    <span className="pp-avatar" aria-hidden="true">{initials(item.fullName)}</span>
                    <span>
                      <strong>{item.fullName}</strong>
                      {item.fullNameAm ? <small>{item.fullNameAm}</small> : null}
                      <small>
                        {[item.gender, item.ageYears !== null ? copy.years(String(item.ageYears)) : null, item.phone].filter(Boolean).join(' · ') || copy.noContact}
                      </small>
                    </span>
                  </button>
                </td>
                <td className="pp-mono">{item.memberNumber}</td>
                <td>{item.householdName ?? '—'}</td>
                <td><span className="pp-chip" data-status={statusLabel(item.status)}>{labels.status[statusLabel(item.status) as keyof typeof labels.status] ?? statusLabel(item.status)}</span></td>
                <td>{formatDate(item.joinedDate)}</td>
                <td className="pp-actions-cell">
                  <RowMenu label={copy.actionsFor(item.fullName)} items={rowActions(item)} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="pp-pagination">
        <p role="status">
          {total === 0 ? copy.noMembersToShow : copy.showing(String(startIndex), String(endIndex), String(total))}
          {loading && data ? copy.updating : ''}
        </p>
        <div className="pp-pagination-controls">
          <label>
            <span className="sr-only">{copy.rowsPerPage}</span>
            <select value={pageSize} onChange={(event) => { setPageSize(Number(event.target.value)); setPage(1); }}>
              {PAGE_SIZES.map((size) => <option key={size} value={size}>{copy.perPage(String(size))}</option>)}
            </select>
          </label>
          <button type="button" className="governance-action" disabled={page <= 1 || loading} onClick={() => setPage((value) => Math.max(1, value - 1))}>{copy.previous}</button>
          <span>{copy.pageOf(String(page), String(totalPages))}</span>
          <button type="button" className="governance-action" disabled={page >= totalPages || loading} onClick={() => setPage((value) => Math.min(totalPages, value + 1))}>{copy.next}</button>
        </div>
      </div>

      {registerOpen ? (
        <MemberRegistrationDialog
          accessToken={accessToken}
          households={households}
          onClose={() => setRegisterOpen(false)}
          onSaved={(notice) => { setRegisterOpen(false); handleSaved(notice); }}
        />
      ) : null}

      {profileId ? (
        <ParishMemberProfile
          accessToken={accessToken}
          membershipId={profileId}
          permissions={permissions}
          onClose={() => setProfileId(null)}
          onSaved={handleSaved}
          onNavigate={(section, filter) => { setProfileId(null); onNavigate(section, filter); }}
        />
      ) : null}

      {editing ? (
        <EditMembershipDialog
          accessToken={accessToken}
          target={{ membershipId: editing.membershipId, memberNumber: editing.memberNumber, status: editing.status, fullName: editing.fullName, householdId: editing.householdId, notes: editing.notes }}
          households={households}
          onClose={() => setEditing(null)}
          onSaved={(notice) => { setEditing(null); handleSaved(notice); }}
        />
      ) : null}

      {statusTarget ? (
        <ChangeStatusDialog
          accessToken={accessToken}
          target={statusTarget}
          onClose={() => setStatusTarget(null)}
          onSaved={(notice) => { setStatusTarget(null); handleSaved(notice); }}
        />
      ) : null}

      {confessorTarget ? (
        <AssignConfessorDialog
          accessToken={accessToken}
          membershipId={confessorTarget.membershipId}
          memberName={confessorTarget.fullName}
          memberPersonId={confessorTarget.personId}
          current={null}
          onClose={() => setConfessorTarget(null)}
          onSaved={(notice) => { setConfessorTarget(null); handleSaved(notice); }}
        />
      ) : null}

      {deleteTarget ? (
        <ParishDialog
          title={copy.deleteTitle}
          eyebrow={copy.deleteEyebrow}
          size="compact"
          busy={deleteBusy}
          error={deleteError}
          onClose={() => { if (!deleteBusy) setDeleteTarget(null); }}
          footer={(
            <div className="pp-dialog-footer-actions">
              <button type="button" className="governance-action" disabled={deleteBusy} onClick={() => setDeleteTarget(null)}>{copy.deleteCancel}</button>
              <button type="button" className="governance-action is-destructive" disabled={deleteBusy} onClick={() => void confirmDeleteMember()}>
                {deleteBusy ? copy.deleting : copy.deleteMember}
              </button>
            </div>
          )}
        >
          <p>{copy.deleteConfirm(deleteTarget.fullName, deleteTarget.memberNumber)}</p>
        </ParishDialog>
      ) : null}
    </div>
  );
}
