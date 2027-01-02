import { useCallback, useEffect, useState } from 'react';
import { getParishData } from '../../api';
import { useTranslation } from '../../i18n';
import { STATUS_OPTIONS, formatDate, initials, statusLabel, useDebouncedValue } from './helpers';
import { ChangeStatusDialog, EditMembershipDialog, type MembershipTarget } from './MembershipDialogs';
import { MemberRegistrationDialog } from './MemberRegistrationDialog';
import { ParishMemberProfile } from './ParishMemberProfile';
import { RowMenu } from './RowMenu';
import type {
  HouseholdSummary,
  MemberDirectoryItem,
  MemberDirectoryPage,
  MembershipStatus,
  ParishDashboard,
  SectionId,
} from './types';

type Props = {
  accessToken: string;
  permissions: string[];
  revision: number;
  onSaved: (notice: string) => void;
  onNavigate: (section: SectionId, filter?: string) => void;
};

type HistoryTab = 'membership' | 'history' | 'units' | 'activity';

export function MembershipManagement({ accessToken, permissions, revision, onSaved, onNavigate }: Props) {
  const { t } = useTranslation();
  const copy = t.parish.memberships;
  const labels = t.parish.labels;
  const canCreate = permissions.includes('registry.memberships:Create');
  const canEdit = permissions.includes('registry.memberships:Edit');

  const [searchInput, setSearchInput] = useState('');
  const search = useDebouncedValue(searchInput, 300);
  const [statusFilter, setStatusFilter] = useState<'all' | MembershipStatus>('all');
  const [page, setPage] = useState(1);
  const pageSize = 25;

  const [data, setData] = useState<MemberDirectoryPage | null>(null);
  const [dashboard, setDashboard] = useState<ParishDashboard | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [localRevision, setLocalRevision] = useState(0);
  const [households, setHouseholds] = useState<HouseholdSummary[]>([]);

  const [registerOpen, setRegisterOpen] = useState(false);
  const [profile, setProfile] = useState<{ membershipId: string; tab: HistoryTab } | null>(null);
  const [editing, setEditing] = useState<MemberDirectoryItem | null>(null);
  const [statusTarget, setStatusTarget] = useState<MembershipTarget | null>(null);

  const reload = useCallback(() => setLocalRevision((value) => value + 1), []);

  useEffect(() => {
    let active = true;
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
    params.set('sort', 'memberNumber');
    params.set('page', String(page));
    params.set('pageSize', String(pageSize));
    void Promise.all([
      getParishData<MemberDirectoryPage>(`members?${params.toString()}`, accessToken),
      getParishData<ParishDashboard>('dashboard', accessToken).catch(() => null),
    ])
      .then(([pageResult, dashboardResult]) => {
        if (!active) return;
        setData(pageResult);
        if (dashboardResult) setDashboard(dashboardResult);
      })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, search, statusFilter, page, revision, localRevision]);

  function handleSaved(notice: string) {
    onSaved(notice);
    reload();
  }

  function statusCount(status: MembershipStatus): number {
    return dashboard?.statusDistribution.find((item) => item.label === status)?.count ?? 0;
  }

  function rowActions(item: MemberDirectoryItem) {
    const actions = [
      { label: copy.openProfile, onClick: () => setProfile({ membershipId: item.membershipId, tab: 'membership' }) },
      { label: copy.history, onClick: () => setProfile({ membershipId: item.membershipId, tab: 'history' }) },
    ];
    if (canEdit) {
      actions.push(
        { label: copy.update, onClick: () => setEditing(item) },
        {
          label: copy.recordStatusChange,
          onClick: () => setStatusTarget({
            membershipId: item.membershipId, memberNumber: item.memberNumber, status: item.status, fullName: item.fullName,
          }),
        },
      );
    }
    return actions;
  }

  const items = data?.items ?? [];
  const total = data?.total ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const startIndex = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const endIndex = Math.min(page * pageSize, total);

  return (
    <div className="pp-section">
      <div className="pp-status-strip" role="group" aria-label={copy.statusFiltersLabel}>
        <button
          type="button"
          className={statusFilter === 'all' ? 'pp-status-card is-active' : 'pp-status-card'}
          aria-pressed={statusFilter === 'all'}
          onClick={() => { setStatusFilter('all'); setPage(1); }}
        >
          <span>{copy.allRecords}</span>
          <strong>{dashboard ? dashboard.totalMembers : '—'}</strong>
        </button>
        {STATUS_OPTIONS.map((status) => (
          <button
            key={status}
            type="button"
            className={statusFilter === status ? 'pp-status-card is-active' : 'pp-status-card'}
            aria-pressed={statusFilter === status}
            onClick={() => { setStatusFilter(status); setPage(1); }}
          >
            <span>{labels.status[status]}</span>
            <strong>{dashboard ? statusCount(status) : '—'}</strong>
          </button>
        ))}
      </div>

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
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setRegisterOpen(true)}>
              <span aria-hidden="true">+</span> {t.parish.common.registerMember}
            </button>
          ) : null}
        </div>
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
              <th scope="col">{copy.columns.member}</th>
              <th scope="col">{copy.columns.memberNumber}</th>
              <th scope="col">{copy.columns.status}</th>
              <th scope="col">{copy.columns.joined}</th>
              <th scope="col">{copy.columns.household}</th>
              <th scope="col">{copy.columns.actions}</th>
            </tr>
          </thead>
          <tbody>
            {loading && !data ? (
              <tr><td className="governance-empty" colSpan={6} role="status">{copy.loading}</td></tr>
            ) : null}
            {!loading && items.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {statusFilter === 'all' && !search.trim()
                    ? copy.empty
                    : copy.noMatch}
                </td>
              </tr>
            ) : null}
            {items.map((item) => (
              <tr key={item.membershipId}>
                <td>
                  <button type="button" className="pp-person-cell" onClick={() => setProfile({ membershipId: item.membershipId, tab: 'membership' })}>
                    <span className="pp-avatar" aria-hidden="true">{initials(item.fullName)}</span>
                    <span>
                      <strong>{item.fullName}</strong>
                      {item.fullNameAm ? <small>{item.fullNameAm}</small> : null}
                    </span>
                  </button>
                </td>
                <td className="pp-mono">{item.memberNumber}</td>
                <td><span className="pp-chip" data-status={statusLabel(item.status)}>{labels.status[statusLabel(item.status) as keyof typeof labels.status] ?? statusLabel(item.status)}</span></td>
                <td>{formatDate(item.joinedDate)}</td>
                <td>{item.householdName ?? '—'}</td>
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
          {total === 0 ? copy.noRecords : copy.showing(String(startIndex), String(endIndex), String(total))}
          {loading && data ? copy.updating : ''}
        </p>
        <div className="pp-pagination-controls">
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

      {profile ? (
        <ParishMemberProfile
          accessToken={accessToken}
          membershipId={profile.membershipId}
          permissions={permissions}
          initialTab={profile.tab}
          onClose={() => setProfile(null)}
          onSaved={handleSaved}
          onNavigate={(section, filter) => { setProfile(null); onNavigate(section, filter); }}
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
    </div>
  );
}
