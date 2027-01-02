import { useCallback, useEffect, useState } from 'react';
import { getParishData } from '../../api';
import { useTranslation } from '../../i18n';
import { formatDate, statusLabel } from './helpers';
import type { CountItem, ParishDashboard as DashboardData, SectionId } from './types';

type Props = {
  accessToken: string;
  canRegister: boolean;
  onOpenMember: (membershipId: string) => void;
  onNavigate: (section: SectionId, filter?: string) => void;
  onRegisterMember: () => void;
  revision: number;
};

const numberFormat = new Intl.NumberFormat();

function DistributionList({ title, items, emptyText }: { title: string; items: CountItem[]; emptyText: string }) {
  const total = items.reduce((sum, item) => sum + item.count, 0);
  return (
    <section className="pp-panel" aria-label={title}>
      <h3 className="pp-panel-title">{title}</h3>
      {total === 0 ? (
        <p className="governance-muted">{emptyText}</p>
      ) : (
        <ul className="pp-distribution">
          {items.map((item) => {
            const share = total === 0 ? 0 : Math.round((item.count / total) * 100);
            return (
              <li key={item.label}>
                <div className="pp-distribution-row">
                  <span>{item.label}</span>
                  <strong>{numberFormat.format(item.count)}</strong>
                </div>
                <div className="pp-bar" aria-hidden="true"><span style={{ width: `${share}%` }} /></div>
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}

export function ParishDashboard({ accessToken, canRegister, onOpenMember, onNavigate, onRegisterMember, revision }: Props) {
  const { t } = useTranslation();
  const copy = t.parish.dashboard;
  const labels = t.parish.labels;
  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<DashboardData>('dashboard', accessToken)
      .then((result) => { if (active) setData(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  useEffect(() => load(), [load, revision]);

  if (loading && !data) {
    return <p className="pp-state" role="status">{copy.loading}</p>;
  }

  if (error && !data) {
    return (
      <div className="pp-state pp-state-error" role="alert">
        <p>{error}</p>
        <button type="button" className="governance-action" onClick={() => load()}>{t.parish.common.tryAgain}</button>
      </div>
    );
  }

  if (!data) return null;

  const isEmpty = data.totalMembers === 0 && data.totalHouseholds === 0 && data.sacramentEntries === 0;
  if (isEmpty) {
    return (
      <section className="pp-panel pp-empty-panel">
        <h3 className="pp-panel-title">{copy.emptyTitle}</h3>
        <p className="governance-muted">{copy.emptyBody}</p>
        <div className="pp-actions">
          {canRegister ? (
            <button type="button" className="governance-primary" onClick={onRegisterMember}>{copy.registerFirstMember}</button>
          ) : null}
          <button type="button" className="governance-action" onClick={() => onNavigate('households')}>{copy.openHouseholds}</button>
        </div>
      </section>
    );
  }

  const closed = data.inactiveMembers + data.transferredMembers + data.deceasedMembers;
  const demographicTotal = data.maleMembers + data.femaleMembers + data.unknownGenderMembers;
  const genderShare = (count: number) => (demographicTotal === 0 ? 0 : Math.round((count / demographicTotal) * 100));

  return (
    <div className="pp-dashboard">
      {error ? <p className="governance-feedback is-error" role="alert">{error}</p> : null}

      <section className="pp-stats" aria-label={copy.keyFigures}>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.registeredMembers}</span>
          <strong>{numberFormat.format(data.totalMembers)}</strong>
          <small>{copy.newInLast30Days(String(data.newRegistrationsLast30Days))}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.activeMembers}</span>
          <strong>{numberFormat.format(data.activeMembers)}</strong>
          <small>{copy.closedRecords(String(closed))}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.households}</span>
          <strong>{numberFormat.format(data.totalHouseholds)}</strong>
          <small>{copy.activeHouseholds(String(data.activeHouseholds))}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.withoutHousehold}</span>
          <strong>{numberFormat.format(data.membersWithoutHousehold)}</strong>
          <small>{copy.withoutHouseholdHint}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.sacramentalRecords}</span>
          <strong>{numberFormat.format(data.sacramentEntries)}</strong>
          <small>{copy.sacramentalRecordsHint}</small>
        </article>
        <article className="pp-stat">
          <span className="pp-stat-label">{copy.newRegistrations}</span>
          <strong>{numberFormat.format(data.newRegistrationsLast30Days)}</strong>
          <small>{copy.newRegistrationsHint}</small>
        </article>
      </section>

      <section className="pp-panel" aria-label={copy.genderPanel}>
        <h3 className="pp-panel-title">{copy.genderTitle}</h3>
        <div className="pp-gender-bar" aria-hidden="true">
          <span className="pp-gender-male" style={{ width: `${genderShare(data.maleMembers)}%` }} />
          <span className="pp-gender-female" style={{ width: `${genderShare(data.femaleMembers)}%` }} />
          <span className="pp-gender-unknown" style={{ width: `${genderShare(data.unknownGenderMembers)}%` }} />
        </div>
        <ul className="pp-gender-legend">
          <li><i className="pp-dot pp-gender-male" aria-hidden="true" />{copy.genderMale} <strong>{numberFormat.format(data.maleMembers)}</strong></li>
          <li><i className="pp-dot pp-gender-female" aria-hidden="true" />{copy.genderFemale} <strong>{numberFormat.format(data.femaleMembers)}</strong></li>
          <li><i className="pp-dot pp-gender-unknown" aria-hidden="true" />{copy.genderNotRecorded} <strong>{numberFormat.format(data.unknownGenderMembers)}</strong></li>
        </ul>
      </section>

      <div className="pp-grid-2">
        <DistributionList title={copy.membershipStatus} items={data.statusDistribution} emptyText={copy.membershipStatusEmpty} />
        <DistributionList title={copy.ageGroups} items={data.ageGroups} emptyText={copy.ageGroupsEmpty} />
      </div>

      <div className="pp-grid-2">
        <section className="pp-panel" aria-label={copy.tasksPanel}>
          <h3 className="pp-panel-title">{copy.tasksTitle}</h3>
          <ul className="pp-tasks">
            {data.pendingTasks.map((task) => (
              <li key={task.key} className={task.count === 0 ? 'is-complete' : ''}>
                <div>
                  <strong>{task.title}</strong>
                  <p>{task.count === 0 ? copy.nothingOutstanding : task.description}</p>
                </div>
                <div className="pp-task-side">
                  <span className="pp-task-count" aria-label={copy.pendingCount(String(task.count))}>{numberFormat.format(task.count)}</span>
                  {task.count > 0 ? (
                    <button
                      type="button"
                      className="governance-action"
                      onClick={() => onNavigate(
                        task.targetSection as SectionId,
                        task.key === 'members-without-household' ? 'household:none' : undefined,
                      )}
                    >
                      {copy.review}
                    </button>
                  ) : (
                    <span className="pp-task-done">{copy.done}</span>
                  )}
                </div>
              </li>
            ))}
          </ul>
        </section>

        <DistributionList title={copy.sacramentsByRegister} items={data.sacramentsByType} emptyText={copy.sacramentsByRegisterEmpty} />
      </div>

      <div className="pp-grid-2">
        <section className="pp-panel" aria-label={copy.recentRegistrationsPanel}>
          <h3 className="pp-panel-title">{copy.recentRegistrationsTitle}</h3>
          {data.recentRegistrations.length === 0 ? (
            <p className="governance-muted">{copy.recentRegistrationsEmpty}</p>
          ) : (
            <ul className="pp-timeline">
              {data.recentRegistrations.map((item) => (
                <li key={item.membershipId}>
                  <button type="button" className="pp-timeline-link" onClick={() => onOpenMember(item.membershipId)}>
                    <span className="pp-avatar" aria-hidden="true">{item.fullName.slice(0, 1).toUpperCase()}</span>
                    <span className="pp-timeline-main">
                      <strong>{item.fullName}</strong>
                      <small>{item.memberNumber}{item.fullNameAm ? ` · ${item.fullNameAm}` : ''}</small>
                    </span>
                    <span className="pp-timeline-side">
                      <span className="pp-chip" data-status={statusLabel(item.status)}>{labels.status[statusLabel(item.status) as keyof typeof labels.status] ?? statusLabel(item.status)}</span>
                      <small>{copy.joined(formatDate(item.joinedDate))}</small>
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="pp-panel" aria-label={copy.recentStatusChangesPanel}>
          <h3 className="pp-panel-title">{copy.recentStatusChangesTitle}</h3>
          {data.recentStatusChanges.length === 0 ? (
            <p className="governance-muted">{copy.recentStatusChangesEmpty}</p>
          ) : (
            <ul className="pp-timeline">
              {data.recentStatusChanges.map((item) => (
                <li key={`${item.membershipId}-${item.effectiveDate}-${item.status}-${item.recordedAtUtc}`}>
                  <button type="button" className="pp-timeline-link" onClick={() => onOpenMember(item.membershipId)}>
                    <span className="pp-timeline-main">
                      <strong>{item.fullName}</strong>
                      <small>{item.memberNumber} · {item.reason || copy.noReason}</small>
                    </span>
                    <span className="pp-timeline-side">
                      <span className="pp-chip" data-status={statusLabel(item.status)}>{labels.status[statusLabel(item.status) as keyof typeof labels.status] ?? statusLabel(item.status)}</span>
                      <small>{copy.effective(formatDate(item.effectiveDate))}</small>
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  );
}
