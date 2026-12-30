import { useCallback, useEffect, useMemo, useState } from 'react';
import { getParishData } from '../../api';
import { formatDate, initials, textOrDash } from './helpers';
import { AssignConfessorDialog } from './ProfileDialogs';
import { RowMenu } from './RowMenu';
import type { ConfessorDirectory, ConfessorSummary } from './types';

type Props = {
  accessToken: string;
  permissions: string[];
  revision: number;
  onSaved: (notice: string) => void;
};

type Target = {
  membershipId: string;
  memberName: string;
  memberPersonId: string;
  current: ConfessorSummary | null;
};

export function ParishConfessors({ accessToken, permissions, revision, onSaved }: Props) {
  const canEdit = permissions.includes('registry.memberships:Edit');
  const [data, setData] = useState<ConfessorDirectory | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [localRevision, setLocalRevision] = useState(0);
  const [target, setTarget] = useState<Target | null>(null);

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<ConfessorDirectory>('confessors', accessToken)
      .then((result) => { if (active) setData(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  useEffect(() => load(), [load, revision, localRevision]);

  const filteredAssignments = useMemo(() => {
    const term = search.trim().toLowerCase();
    const rows = data?.assignments ?? [];
    if (!term) return rows;
    return rows.filter((row) =>
      [row.memberName, row.memberNumber, row.confessorName].some((value) => value && value.toLowerCase().includes(term)));
  }, [data, search]);

  const filteredUnassigned = useMemo(() => {
    const term = search.trim().toLowerCase();
    const rows = data?.unassignedMembers ?? [];
    if (!term) return rows;
    return rows.filter((row) =>
      [row.memberName, row.memberNumber].some((value) => value && value.toLowerCase().includes(term)));
  }, [data, search]);

  function handleSaved(notice: string) {
    setTarget(null);
    onSaved(notice);
    setLocalRevision((value) => value + 1);
  }

  const assignments = data?.assignments ?? [];
  const unassigned = data?.unassignedMembers ?? [];
  const confessors = data?.confessors ?? [];

  return (
    <div className="pp-section">
      <section className="pp-stats pp-stats-compact" aria-label="Confessor figures">
        <article className="pp-stat">
          <span className="pp-stat-label">Members with a confessor</span>
          <strong>{loading && !data ? '—' : assignments.length}</strong>
          <small>active members assigned</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">Without a confessor</span>
          <strong>{loading && !data ? '—' : unassigned.length}</strong>
          <small>active members to assign</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">Confessors serving</span>
          <strong>{loading && !data ? '—' : confessors.length}</strong>
          <small>ንስሐ አባት serving members</small>
        </article>
      </section>

      {confessors.length > 0 ? (
        <section className="pp-panel" aria-label="Confessors and their member counts">
          <h3 className="pp-panel-title">Confessors serving this parish</h3>
          <ul className="pp-confessor-chips">
            {confessors.map((confessor) => (
              <li key={`${confessor.personId ?? confessor.name}`}>
                <span className="pp-avatar" aria-hidden="true">{initials(confessor.name)}</span>
                <span>
                  <strong>{confessor.name}</strong>
                  <small>{confessor.assignedMemberCount} member{confessor.assignedMemberCount === 1 ? '' : 's'}{confessor.phone ? ` · ${confessor.phone}` : ''}</small>
                </span>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

      <div className="pp-toolbar">
        <div className="pp-toolbar-main">
          <label className="pp-search">
            <span className="sr-only">Search confessor assignments</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search by member name, member number or confessor"
            />
          </label>
        </div>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : null}

      <section aria-label="Members without a confessor">
        <div className="pp-panel-head">
          <h3 className="pp-panel-title">Members without a confessor ({unassigned.length})</h3>
        </div>
        {loading && !data ? (
          <p className="pp-state" role="status">Loading confessor records…</p>
        ) : filteredUnassigned.length === 0 ? (
          <p className="governance-muted pp-empty-inline">
            {unassigned.length === 0 ? 'Every active member has a confessor recorded.' : 'No unassigned members match this search.'}
          </p>
        ) : (
          <div className="governance-table-wrap">
            <table className="governance-table pp-table">
              <thead>
                <tr>
                  <th scope="col">Member</th>
                  <th scope="col">Member #</th>
                  <th scope="col">Joined</th>
                  <th scope="col">Actions</th>
                </tr>
              </thead>
              <tbody>
                {filteredUnassigned.map((row) => (
                  <tr key={row.membershipId}>
                    <td>
                      <div className="pp-person-cell pp-person-cell-static">
                        <span className="pp-avatar" aria-hidden="true">{initials(row.memberName)}</span>
                        <span><strong>{row.memberName}</strong></span>
                      </div>
                    </td>
                    <td className="pp-mono">{row.memberNumber}</td>
                    <td>{formatDate(row.joinedDate)}</td>
                    <td className="pp-actions-cell">
                      {canEdit ? (
                        <button
                          type="button"
                          className="governance-action"
                          onClick={() => setTarget({ membershipId: row.membershipId, memberName: row.memberName, memberPersonId: row.personId, current: null })}
                        >
                          Assign confessor
                        </button>
                      ) : <span className="governance-muted">View only</span>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section aria-label="Members with a confessor">
        <div className="pp-panel-head">
          <h3 className="pp-panel-title">Current confessor assignments ({assignments.length})</h3>
        </div>
        {loading && !data ? null : filteredAssignments.length === 0 ? (
          <p className="governance-muted pp-empty-inline">
            {assignments.length === 0 ? 'No member has a confessor recorded yet.' : 'No assignments match this search.'}
          </p>
        ) : (
          <div className="governance-table-wrap">
            <table className="governance-table pp-table">
              <thead>
                <tr>
                  <th scope="col">Member</th>
                  <th scope="col">Member #</th>
                  <th scope="col">Confessor</th>
                  <th scope="col">Since</th>
                  <th scope="col">Actions</th>
                </tr>
              </thead>
              <tbody>
                {filteredAssignments.map((row) => (
                  <tr key={row.membershipId}>
                    <td>
                      <div className="pp-person-cell pp-person-cell-static">
                        <span className="pp-avatar" aria-hidden="true">{initials(row.memberName)}</span>
                        <span><strong>{row.memberName}</strong></span>
                      </div>
                    </td>
                    <td className="pp-mono">{row.memberNumber}</td>
                    <td>{textOrDash(row.confessorName)}</td>
                    <td>{row.assignedAtUtc ? formatDate(row.assignedAtUtc) : '—'}</td>
                    <td className="pp-actions-cell">
                      <RowMenu
                        label={`Confessor actions for ${row.memberName}`}
                        items={[
                          ...(canEdit ? [{
                            label: 'Change confessor',
                            onClick: () => setTarget({
                              membershipId: row.membershipId,
                              memberName: row.memberName,
                              memberPersonId: row.memberPersonId,
                              current: { personId: row.confessorPersonId, name: row.confessorName, phone: null },
                            }),
                          }] : []),
                        ]}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {!loading && data && data.assignments.length === 0 && data.unassignedMembers.length === 0 ? (
        <p className="governance-muted">No active members with a membership record yet.</p>
      ) : null}

      {target ? (
        <AssignConfessorDialog
          accessToken={accessToken}
          membershipId={target.membershipId}
          memberName={target.memberName}
          memberPersonId={target.memberPersonId}
          current={target.current}
          onClose={() => setTarget(null)}
          onSaved={handleSaved}
        />
      ) : null}
    </div>
  );
}
