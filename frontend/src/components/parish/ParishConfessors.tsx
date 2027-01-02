import { useCallback, useEffect, useMemo, useState } from 'react';
import { getParishData } from '../../api';
import { useTranslation } from '../../i18n';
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
  const { t } = useTranslation();
  const copy = t.parish.confessors;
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
      <section className="pp-stats pp-stats-compact" aria-label={copy.figuresLabel}>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.withConfessor}</span>
          <strong>{loading && !data ? '—' : assignments.length}</strong>
          <small>{copy.withConfessorHint}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.withoutConfessor}</span>
          <strong>{loading && !data ? '—' : unassigned.length}</strong>
          <small>{copy.withoutConfessorHint}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.serving}</span>
          <strong>{loading && !data ? '—' : confessors.length}</strong>
          <small>{copy.servingHint}</small>
        </article>
      </section>

      {confessors.length > 0 ? (
        <section className="pp-panel" aria-label={copy.servingPanelLabel}>
          <h3 className="pp-panel-title">{copy.servingTitle}</h3>
          <ul className="pp-confessor-chips">
            {confessors.map((confessor) => (
              <li key={`${confessor.personId ?? confessor.name}`}>
                <span className="pp-avatar" aria-hidden="true">{initials(confessor.name)}</span>
                <span>
                  <strong>{confessor.name}</strong>
                  <small>{copy.memberCount(String(confessor.assignedMemberCount))}{confessor.phone ? ` · ${confessor.phone}` : ''}</small>
                </span>
              </li>
            ))}
          </ul>
        </section>
      ) : null}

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
        </div>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>{t.parish.common.tryAgain}</button>
        </div>
      ) : null}

      <section aria-label={copy.withoutPanel}>
        <div className="pp-panel-head">
          <h3 className="pp-panel-title">{copy.withoutTitle(String(unassigned.length))}</h3>
        </div>
        {loading && !data ? (
          <p className="pp-state" role="status">{copy.loading}</p>
        ) : filteredUnassigned.length === 0 ? (
          <p className="governance-muted pp-empty-inline">
            {unassigned.length === 0 ? copy.everyoneAssigned : copy.noUnassignedMatch}
          </p>
        ) : (
          <div className="governance-table-wrap">
            <table className="governance-table pp-table">
              <thead>
                <tr>
                  <th scope="col">{copy.columns.member}</th>
                  <th scope="col">{copy.columns.memberNumber}</th>
                  <th scope="col">{copy.columns.joined}</th>
                  <th scope="col">{copy.columns.actions}</th>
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
                          {copy.assign}
                        </button>
                      ) : <span className="governance-muted">{t.parish.common.viewOnly}</span>}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section aria-label={copy.withPanel}>
        <div className="pp-panel-head">
          <h3 className="pp-panel-title">{copy.currentTitle(String(assignments.length))}</h3>
        </div>
        {loading && !data ? null : filteredAssignments.length === 0 ? (
          <p className="governance-muted pp-empty-inline">
            {assignments.length === 0 ? copy.noAssignments : copy.noAssignmentsMatch}
          </p>
        ) : (
          <div className="governance-table-wrap">
            <table className="governance-table pp-table">
              <thead>
                <tr>
                  <th scope="col">{copy.columns.member}</th>
                  <th scope="col">{copy.columns.memberNumber}</th>
                  <th scope="col">{copy.columns.confessor}</th>
                  <th scope="col">{copy.columns.since}</th>
                  <th scope="col">{copy.columns.actions}</th>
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
                        label={copy.actionsFor(row.memberName)}
                        items={[
                          ...(canEdit ? [{
                            label: copy.change,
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
        <p className="governance-muted">{copy.noActiveMembers}</p>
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
