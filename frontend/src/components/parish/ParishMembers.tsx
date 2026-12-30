import { useCallback, useEffect, useRef, useState } from 'react';
import { getOrganizationData, getParishData } from '../../api';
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
import { ParishMemberProfile } from './ParishMemberProfile';
import { RowMenu } from './RowMenu';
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
  onOpenMember?: (membershipId: string) => void;
  onNavigate: (section: SectionId, filter?: string) => void;
};

const PAGE_SIZES = [10, 25, 50];

export function ParishMembers({
  accessToken, permissions, revision, initialFilter, focusMembershipId, autoOpenRegister,
  onFocusHandled, onRegisterHandled, onSaved, onOpenMember, onNavigate,
}: Props) {
  const canCreate = permissions.includes('registry.memberships:Create');
  const canEdit = permissions.includes('registry.memberships:Edit');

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

  function rowActions(item: MemberDirectoryItem) {
    const actions = [{ label: 'Open profile', onClick: () => setProfileId(item.membershipId) }];
    if (canEdit) {
      actions.push(
        { label: 'Edit membership record', onClick: () => setEditing(item) },
        {
          label: 'Change status',
          onClick: () => setStatusTarget({ membershipId: item.membershipId, memberNumber: item.memberNumber, status: item.status, fullName: item.fullName }),
        },
        { label: 'Assign / change confessor', onClick: () => setConfessorTarget(item) },
      );
    }
    return actions;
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
            <span className="sr-only">Search members</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={searchInput}
              onChange={(event) => { setSearchInput(event.target.value); setPage(1); }}
              placeholder="Search by name, member number or phone number"
            />
          </label>
        </div>
        <div className="pp-toolbar-actions">
          {filtersActive ? <button type="button" className="governance-action" onClick={clearFilters}>Clear filters</button> : null}
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setRegisterOpen(true)}>
              <span aria-hidden="true">+</span> Register member
            </button>
          ) : null}
        </div>
      </div>

      <div className="pp-filters" role="group" aria-label="Member filters">
        <label className="pp-filter">
          <span>Status</span>
          <select value={statusFilter} onChange={(event) => changeFilter(setStatusFilter, event.target.value)}>
            <option value="all">All statuses</option>
            <option value="Active">Active</option>
            <option value="Inactive">Inactive</option>
            <option value="Transferred">Transferred</option>
            <option value="Deceased">Deceased</option>
          </select>
        </label>
        <label className="pp-filter">
          <span>Gender</span>
          <select value={genderFilter} onChange={(event) => changeFilter(setGenderFilter, event.target.value)}>
            <option value="all">All</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
            <option value="Unknown">Not recorded</option>
          </select>
        </label>
        <label className="pp-filter">
          <span>Age group</span>
          <select value={ageGroupFilter} onChange={(event) => changeFilter(setAgeGroupFilter, event.target.value)}>
            <option value="all">All ages</option>
            {AGE_GROUP_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
          </select>
        </label>
        <label className="pp-filter">
          <span>Organization unit</span>
          <select value={unitFilter} onChange={(event) => changeFilter(setUnitFilter, event.target.value)}>
            <option value="all">All units</option>
            {units.map((unit) => <option key={unit.id} value={unit.id}>{unit.name}</option>)}
          </select>
        </label>
        <label className="pp-filter">
          <span>Household</span>
          <select value={householdFilter} onChange={(event) => changeFilter(setHouseholdFilter, event.target.value)}>
            <option value="all">All members</option>
            <option value="none">Without a household</option>
            {households.map((household) => (
              <option key={household.id} value={household.id}>{household.householdNumber} — {household.name}</option>
            ))}
          </select>
        </label>
        <label className="pp-filter">
          <span>Sort by</span>
          <select value={`${sort}:${direction}`} onChange={(event) => {
            const [nextSort, nextDirection] = event.target.value.split(':');
            setSort(nextSort);
            setDirection(nextDirection === 'desc' ? 'desc' : 'asc');
            setPage(1);
          }}>
            <option value="memberNumber:asc">Member number (A → Z)</option>
            <option value="memberNumber:desc">Member number (Z → A)</option>
            <option value="name:asc">Name (A → Z)</option>
            <option value="name:desc">Name (Z → A)</option>
            <option value="joinedDate:desc">Newest joined</option>
            <option value="joinedDate:asc">Oldest joined</option>
            <option value="status:asc">Status</option>
          </select>
        </label>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={reload}>Try again</button>
        </div>
      ) : null}

      <div className="governance-table-wrap">
        <table className="governance-table pp-table">
          <thead>
            <tr>
              <th scope="col">Member</th>
              <th scope="col">Member #</th>
              <th scope="col">Household</th>
              <th scope="col">Status</th>
              <th scope="col">Joined</th>
              <th scope="col">Actions</th>
            </tr>
          </thead>
          <tbody>
            {loading && !data ? (
              <tr><td className="governance-empty" colSpan={6} role="status">Loading members…</td></tr>
            ) : null}
            {!loading && items.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {filtersActive ? (
                    <>
                      No members match these filters.{' '}
                      <button type="button" className="pp-link-button" onClick={clearFilters}>Clear filters</button>
                    </>
                  ) : (
                    <>No members have been registered yet.{canCreate ? ' Use “Register member” to add the first one.' : ''}</>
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
                        {[item.gender, item.ageYears !== null ? `${item.ageYears} yrs` : null, item.phone].filter(Boolean).join(' · ') || 'No contact details'}
                      </small>
                    </span>
                  </button>
                </td>
                <td className="pp-mono">{item.memberNumber}</td>
                <td>{item.householdName ?? '—'}</td>
                <td><span className="pp-chip" data-status={statusLabel(item.status)}>{statusLabel(item.status)}</span></td>
                <td>{formatDate(item.joinedDate)}</td>
                <td className="pp-actions-cell">
                  <RowMenu label={`Actions for ${item.fullName}`} items={rowActions(item)} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="pp-pagination">
        <p role="status">
          {total === 0 ? 'No members to show' : `Showing ${startIndex}–${endIndex} of ${total} member${total === 1 ? '' : 's'}`}
          {loading && data ? ' · updating…' : ''}
        </p>
        <div className="pp-pagination-controls">
          <label>
            <span className="sr-only">Rows per page</span>
            <select value={pageSize} onChange={(event) => { setPageSize(Number(event.target.value)); setPage(1); }}>
              {PAGE_SIZES.map((size) => <option key={size} value={size}>{size} per page</option>)}
            </select>
          </label>
          <button type="button" className="governance-action" disabled={page <= 1 || loading} onClick={() => setPage((value) => Math.max(1, value - 1))}>Previous</button>
          <span>Page {page} of {totalPages}</span>
          <button type="button" className="governance-action" disabled={page >= totalPages || loading} onClick={() => setPage((value) => Math.min(totalPages, value + 1))}>Next</button>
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
    </div>
  );
}
