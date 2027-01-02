import { useCallback, useEffect, useState } from 'react';
import { deleteParishData, getParishData } from '../../api';
import { useTranslation } from '../../i18n';
import {
  formatDate,
  formatDateTime,
  formatDualDate,
  initials,
  memberLocationText,
  relationshipLabel,
  sacramentLabel,
  sacramentShortLabel,
  statusLabel,
  textOrDash,
} from './helpers';
import { AssignUnitDialog, EditMembershipDialog, ChangeStatusDialog, EndUnitDialog } from './MembershipDialogs';
import { AssignConfessorDialog, EditParishProfileDialog, EditPersonDialog } from './ProfileDialogs';
import { ParishDialog } from './ParishDialog';
import type { HouseholdSummary, MemberOverview, MemberUnitAssignment, SectionId } from './types';

type TabId = 'personal' | 'membership' | 'household' | 'sacraments' | 'confessor' | 'history' | 'units' | 'activity';
type DialogId = null | 'person' | 'membership' | 'profile' | 'confessor' | 'unit' | 'status' | 'endUnit';

type Props = {
  accessToken: string;
  membershipId: string;
  permissions: string[];
  onClose: () => void;
  onSaved: (notice: string) => void;
  onNavigate: (section: SectionId, filter?: string) => void;
  initialTab?: TabId;
};

const TABS: { id: TabId; label: string }[] = [
  { id: 'personal', label: 'Personal information' },
  { id: 'membership', label: 'Parish membership' },
  { id: 'household', label: 'Household' },
  { id: 'sacraments', label: 'Sacraments' },
  { id: 'confessor', label: 'Confessor' },
  { id: 'history', label: 'Membership history' },
  { id: 'units', label: 'Organizational assignments' },
  { id: 'activity', label: 'Activity history' },
];

function Detail({ label, value }: { label: string; value: React.ReactNode }) {
  return (
    <div className="pp-detail">
      <dt>{label}</dt>
      <dd>{value === null || value === undefined || value === '' ? '—' : value}</dd>
    </div>
  );
}

export function ParishMemberProfile({ accessToken, membershipId, permissions, onClose, onSaved, onNavigate, initialTab = 'personal' }: Props) {
  const { t } = useTranslation();
  const membersCopy = t.parish.members;
  const [overview, setOverview] = useState<MemberOverview | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [tab, setTab] = useState<TabId>(initialTab);
  const [dialog, setDialog] = useState<DialogId>(null);
  const [endTerm, setEndTerm] = useState<MemberUnitAssignment | null>(null);
  const [households, setHouseholds] = useState<HouseholdSummary[]>([]);
  const [revision, setRevision] = useState(0);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const canEdit = permissions.includes('registry.memberships:Edit');
  const canDelete = permissions.includes('registry.memberships:Delete');

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<MemberOverview>(`members/${membershipId}/overview`, accessToken)
      .then((result) => { if (active) setOverview(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, membershipId]);

  useEffect(() => load(), [load, revision]);

  function openDialog(next: DialogId) {
    setError('');
    if (next === 'membership' && households.length === 0) {
      void getParishData<HouseholdSummary[]>('households', accessToken)
        .then(setHouseholds)
        .catch(() => setHouseholds([]));
    }
    setDialog(next);
  }

  function handleSaved(notice: string) {
    setDialog(null);
    setEndTerm(null);
    onSaved(notice);
    setRevision((value) => value + 1);
  }

  async function handleDelete() {
    if (!member || deleting) return;
    setDeleting(true);
    setError('');
    try {
      await deleteParishData(`members/${membershipId}`, accessToken);
      onSaved(membersCopy.deletedNotice(member.fullName));
      onClose();
    } catch (e) {
      setError(e instanceof Error ? e.message : membersCopy.deleteFailed);
      setConfirmDelete(false);
    } finally {
      setDeleting(false);
    }
  }

  const member = overview?.member;
  const person = overview?.person;
  const profile = overview?.profile;
  const household = overview?.household;
  const activeTerms = overview?.unitAssignments.filter((term) => term.isActive) ?? [];

  const footer = (
    <div className="pp-dialog-footer-actions">
      {canDelete && member ? (
        <button type="button" className="governance-action is-destructive" disabled={deleting} onClick={() => setConfirmDelete(true)}>
          {membersCopy.deleteMember}
        </button>
      ) : null}
      {canEdit && member ? (
        <button type="button" className="governance-action" disabled={deleting} onClick={() => openDialog('status')}>
          Change status
        </button>
      ) : null}
      <button type="button" className="governance-primary" disabled={deleting} onClick={onClose}>Close profile</button>
    </div>
  );

  return (
    <>
      <ParishDialog
        title={member ? member.fullName : 'Member profile'}
        eyebrow={member ? `Parish member · ${member.memberNumber}` : 'Parish member'}
        description={member
          ? [member.fullNameAm, member.status ? `Status: ${statusLabel(member.status)}` : null, member.householdName ? `Household: ${member.householdName}` : null]
            .filter(Boolean).join(' · ')
          : undefined}
        size="wide"
        onClose={() => { if (!deleting) onClose(); }}
        busy={deleting}
        error={dialog === null ? error : ''}
        footer={footer}
      >
        {confirmDelete && member ? (
          <div className="pp-confirm" role="alertdialog" aria-label={membersCopy.deleteEyebrow}>
            <p>{membersCopy.deleteConfirm(member.fullName, member.memberNumber)}</p>
            <div className="pp-actions">
              <button type="button" className="governance-action is-destructive" disabled={deleting} onClick={() => void handleDelete()}>
                {deleting ? membersCopy.deleting : membersCopy.deleteMember}
              </button>
              <button type="button" className="governance-action" disabled={deleting} onClick={() => setConfirmDelete(false)}>{membersCopy.deleteCancel}</button>
            </div>
          </div>
        ) : null}
        {loading && !overview ? (
          <p className="pp-state" role="status">Loading the member profile…</p>
        ) : !overview || !member ? (
          <div className="pp-state pp-state-error" role="alert">
            <p>{error || 'This member could not be loaded.'}</p>
            <button type="button" className="governance-action" onClick={() => load()}>Try again</button>
          </div>
        ) : (
          <>
            <div className="pp-profile-tabs" role="tablist" aria-label="Member profile sections">
              {TABS.map((entry) => {
                const count = entry.id === 'sacraments' ? overview.sacraments.length
                  : entry.id === 'units' ? overview.unitAssignments.length
                    : entry.id === 'history' ? overview.membershipHistory.length
                      : null;
                return (
                  <button
                    key={entry.id}
                    type="button"
                    role="tab"
                    id={`pp-tab-${entry.id}`}
                    aria-selected={tab === entry.id}
                    aria-controls={`pp-panel-${entry.id}`}
                    className={tab === entry.id ? 'pp-profile-tab is-active' : 'pp-profile-tab'}
                    onClick={() => setTab(entry.id)}
                  >
                    {entry.label}
                    {count !== null ? <span className="pp-tab-count">{count}</span> : null}
                  </button>
                );
              })}
            </div>

            <div className="pp-profile-panels">
              {tab === 'personal' ? (
                <section id="pp-panel-personal" role="tabpanel" aria-labelledby="pp-tab-personal" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Personal information</h3>
                    {canEdit && person ? (
                      <button type="button" className="governance-action" onClick={() => openDialog('person')}>Edit personal information</button>
                    ) : null}
                  </div>
                  {person ? (
                    <dl className="pp-detail-grid">
                      <Detail label="Full name" value={person.fullName} />
                      <Detail label="Full name (አማርኛ)" value={person.fullNameAm} />
                      <Detail label="Gender" value={person.gender} />
                      <Detail label="Date of birth" value={person.dateOfBirth ? `${formatDate(person.dateOfBirth)}${person.ageYears !== null ? ` · ${person.ageYears} years` : ''}` : null} />
                      <Detail label="Age group" value={person.ageGroup} />
                      <Detail label="Phone number" value={person.phone} />
                      <Detail label="Email address" value={person.email} />
                      <Detail label="National ID (Fayda / FIN)" value={person.nationalId} />
                      <Detail label="Person code" value={person.code} />
                    </dl>
                  ) : <p className="governance-muted">No person record is linked to this membership.</p>}
                </section>
              ) : null}

              {tab === 'membership' ? (
                <section id="pp-panel-membership" role="tabpanel" aria-labelledby="pp-tab-membership" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Parish membership</h3>
                    {canEdit ? (
                      <div className="pp-actions">
                        <button type="button" className="governance-action" onClick={() => openDialog('profile')}>Edit parish profile</button>
                        <button type="button" className="governance-action" onClick={() => openDialog('membership')}>Edit membership record</button>
                      </div>
                    ) : null}
                  </div>
                  <dl className="pp-detail-grid">
                    <Detail label="Member number" value={member.memberNumber} />
                    <Detail label="Status" value={<span className="pp-chip" data-status={statusLabel(member.status)}>{statusLabel(member.status)}</span>} />
                    <Detail label="Joined date" value={formatDualDate(member.joinedDate, member.joinedDateDual)} />
                    <Detail label="Ended date" value={member.endedDate ? formatDualDate(member.endedDate, member.endedDateDual) : 'Not ended'} />
                    <Detail label="Household" value={member.householdName ? `${member.householdNumber ?? ''} — ${member.householdName}` : 'Not linked'} />
                    <Detail label="Notes" value={member.notes} />
                  </dl>
                  <h4 className="pp-subheading">Parish profile</h4>
                  {profile ? (
                    <dl className="pp-detail-grid">
                      <Detail label="Christian name (ስመ ክርስትና)" value={profile.christianName} />
                      <Detail label="Marital status (የጋብቻ ሁኔታ)" value={profile.maritalStatus} />
                      <Detail label="Education level" value={profile.educationLevel} />
                      <Detail label="Field of study" value={profile.fieldOfStudy} />
                      <Detail label="Occupation" value={profile.occupation} />
                      <Detail label="Address (city / sub-city / kebele)" value={memberLocationText(profile)} />
                      <Detail label="Secondary phone" value={profile.secondaryPhone} />
                    </dl>
                  ) : (
                    <p className="governance-muted">No parish profile has been recorded yet.{canEdit ? ' Use “Edit parish profile” to add one.' : ''}</p>
                  )}
                </section>
              ) : null}

              {tab === 'household' ? (
                <section id="pp-panel-household" role="tabpanel" aria-labelledby="pp-tab-household" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Household</h3>
                    <button type="button" className="governance-action" onClick={() => onNavigate('households', household?.id)}>Open in households</button>
                  </div>
                  {household ? (
                    <>
                      <dl className="pp-detail-grid">
                        <Detail label="Household" value={`${household.householdNumber} — ${household.name}`} />
                        <Detail label="Head of household" value={household.headName ?? 'Not assigned'} />
                        <Detail label="Phone" value={household.phone} />
                        <Detail label="Address" value={memberLocationText(household)} />
                      </dl>
                      <h4 className="pp-subheading">Household roster ({overview.householdMembers.length})</h4>
                      {overview.householdMembers.length === 0 ? (
                        <p className="governance-muted">No one is on this household’s roster yet.</p>
                      ) : (
                        <ul className="pp-roster">
                          {overview.householdMembers.map((entry) => (
                            <li key={entry.id}>
                              <span className="pp-avatar" aria-hidden="true">{initials(entry.fullName)}</span>
                              <div className="pp-roster-main">
                                <strong>{entry.fullName}{entry.isHead ? <span className="pp-badge">Head</span> : null}</strong>
                                <small>{relationshipLabel(entry.relationship)}{entry.memberNumber ? ` · ${entry.memberNumber}` : ''}</small>
                              </div>
                              {entry.membershipStatus ? <span className="pp-chip" data-status={statusLabel(entry.membershipStatus)}>{statusLabel(entry.membershipStatus)}</span> : null}
                            </li>
                          ))}
                        </ul>
                      )}
                    </>
                  ) : (
                    <p className="governance-muted">This member is not linked to a household. Use “Edit membership record” to link one.</p>
                  )}
                </section>
              ) : null}

              {tab === 'sacraments' ? (
                <section id="pp-panel-sacraments" role="tabpanel" aria-labelledby="pp-tab-sacraments" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Sacraments</h3>
                    <button type="button" className="governance-action" onClick={() => onNavigate('sacraments')}>Open sacrament registry</button>
                  </div>
                  {overview.sacraments.length === 0 ? (
                    <p className="governance-muted">No sacramental records have been entered for this member.</p>
                  ) : (
                    <ul className="pp-record-list">
                      {overview.sacraments.map((entry) => (
                        <li key={entry.id}>
                          <div className="pp-record-head">
                            <strong>{sacramentLabel(entry.type)}</strong>
                            <span className="pp-record-number">{entry.entryNumber}</span>
                          </div>
                          <p className="pp-record-meta">
                            {formatDualDate(entry.eventDate, entry.eventDateDual)}
                            {entry.location ? ` · ${entry.location}` : ''}
                            {entry.officiant ? ` · ${entry.officiant}` : ''}
                          </p>
                          {entry.christianName ? <p className="pp-record-meta">Christian name: {entry.christianName}</p> : null}
                          {entry.correctsEntryId ? (
                            <p className="pp-record-flag">Correction of an earlier entry — {textOrDash(entry.correctionReason)}</p>
                          ) : null}
                        </li>
                      ))}
                    </ul>
                  )}
                </section>
              ) : null}

              {tab === 'confessor' ? (
                <section id="pp-panel-confessor" role="tabpanel" aria-labelledby="pp-tab-confessor" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Confessor (ንስሐ አባት)</h3>
                    {canEdit ? (
                      <button type="button" className="governance-action" onClick={() => openDialog('confessor')}>
                        {overview.confessor ? 'Change confessor' : 'Assign confessor'}
                      </button>
                    ) : null}
                  </div>
                  {overview.confessor ? (
                    <div className="pp-confessor-card">
                      <span className="pp-avatar pp-avatar-large" aria-hidden="true">{initials(overview.confessor.name ?? '?')}</span>
                      <div>
                        <strong>{overview.confessor.name}</strong>
                        <small>{overview.confessor.phone ?? 'No phone recorded'}</small>
                        {overview.confessor.personId ? <small>Linked person record</small> : <small>Recorded by name</small>}
                      </div>
                    </div>
                  ) : (
                    <p className="governance-muted">No confessor has been recorded for this member.</p>
                  )}
                  {overview.confessorHistory.length > 0 ? (
                    <>
                      <h4 className="pp-subheading">Confessor assignment history</h4>
                      <ol className="pp-history">
                        {overview.confessorHistory.map((entry) => {
                          const from = entry.fromConfessorName ?? (entry.fromConfessorPersonId ? 'Linked person' : null);
                          const to = entry.toConfessorName ?? (entry.action === 'ConfessorCleared' ? 'Assignment removed' : 'Linked person');
                          return (
                            <li key={entry.id}>
                              <span className="pp-history-dot" aria-hidden="true" />
                              <div>
                                <strong>{from ? `${from} → ${to}` : `${to} assigned`}</strong>
                                <small>
                                  {entry.actorUserName ? `By ${entry.actorUserName} · ` : ''}
                                  {formatDateTime(entry.occurredAtUtc)}
                                </small>
                              </div>
                            </li>
                          );
                        })}
                      </ol>
                    </>
                  ) : null}
                  <p className="registry-hint">Confessor changes are kept in the assignment history and activity log so previous assignments are never lost.</p>
                </section>
              ) : null}

              {tab === 'history' ? (
                <section id="pp-panel-history" role="tabpanel" aria-labelledby="pp-tab-history" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Membership history</h3>
                    {canEdit ? <button type="button" className="governance-action" onClick={() => openDialog('status')}>Record status change</button> : null}
                  </div>
                  {overview.membershipHistory.length === 0 ? (
                    <p className="governance-muted">No status history has been recorded.</p>
                  ) : (
                    <ol className="pp-history">
                      {overview.membershipHistory.map((entry) => (
                        <li key={entry.id}>
                          <span className="pp-history-dot" aria-hidden="true" />
                          <div>
                            <div className="pp-history-head">
                              <span className="pp-chip" data-status={statusLabel(entry.status)}>{statusLabel(entry.status)}</span>
                              <time dateTime={entry.effectiveDate}>{formatDualDate(entry.effectiveDate, entry.effectiveDateDual)}</time>
                            </div>
                            {entry.reason ? <p>{entry.reason}</p> : <p className="governance-muted">No reason recorded</p>}
                            <small>Recorded {formatDateTime(entry.recordedAtUtc)}</small>
                          </div>
                        </li>
                      ))}
                    </ol>
                  )}
                  <h4 className="pp-subheading">Previous membership records</h4>
                  {overview.otherMemberships.length === 0 ? (
                    <p className="governance-muted">This is the only membership record for this person.</p>
                  ) : (
                    <ul className="pp-record-list">
                      {overview.otherMemberships.map((record) => (
                        <li key={record.membershipId}>
                          <div className="pp-record-head">
                            <strong>{record.memberNumber}</strong>
                            <span className="pp-chip" data-status={statusLabel(record.status)}>{statusLabel(record.status)}</span>
                          </div>
                          <p className="pp-record-meta">
                            {formatDate(record.joinedDate)} — {record.endedDate ? formatDate(record.endedDate) : 'present'}
                          </p>
                        </li>
                      ))}
                    </ul>
                  )}
                </section>
              ) : null}

              {tab === 'units' ? (
                <section id="pp-panel-units" role="tabpanel" aria-labelledby="pp-tab-units" className="pp-profile-panel">
                  <div className="pp-panel-head">
                    <h3>Organizational assignments</h3>
                    {canEdit && member.status === 'Active' ? (
                      <button type="button" className="governance-action" onClick={() => openDialog('unit')}>Associate organization unit</button>
                    ) : null}
                  </div>
                  {overview.unitAssignments.length === 0 ? (
                    <p className="governance-muted">
                      This member has no organization unit assignments.
                      {member.status !== 'Active' ? ' Only active memberships can be associated with a unit.' : ''}
                    </p>
                  ) : (
                    <ul className="pp-record-list">
                      {overview.unitAssignments.map((term) => (
                        <li key={term.id}>
                          <div className="pp-record-head">
                            <strong>{term.unitCode ? `${term.unitCode} — ` : ''}{term.unitName}</strong>
                            <span className="pp-chip" data-status={term.isActive ? 'Active' : 'Inactive'}>{term.isActive ? 'Current' : 'Ended'}</span>
                          </div>
                          <p className="pp-record-meta">
                            {formatDate(term.startDate)} — {term.endDate ? formatDate(term.endDate) : 'present'}
                            {term.unitNameAm ? ` · ${term.unitNameAm}` : ''}
                          </p>
                          {term.isActive && canEdit ? (
                            <button type="button" className="governance-action" onClick={() => { setEndTerm(term); setDialog('endUnit'); }}>End assignment</button>
                          ) : null}
                        </li>
                      ))}
                    </ul>
                  )}
                </section>
              ) : null}

              {tab === 'activity' ? (
                <section id="pp-panel-activity" role="tabpanel" aria-labelledby="pp-tab-activity" className="pp-profile-panel">
                  <div className="pp-panel-head"><h3>Activity history</h3></div>
                  {overview.activity.length === 0 ? (
                    <p className="governance-muted">No recorded activity for this member yet.</p>
                  ) : (
                    <ol className="pp-history pp-activity-list">
                      {overview.activity.map((entry) => (
                        <li key={entry.id}>
                          <span className="pp-history-dot" aria-hidden="true" />
                          <div>
                            <strong>{entry.summary ?? `${entry.entityName} ${entry.action}`}</strong>
                            <small>{entry.actorUserName ? `By ${entry.actorUserName} · ` : ''}{formatDateTime(entry.occurredAtUtc)}</small>
                          </div>
                        </li>
                      ))}
                    </ol>
                  )}
                </section>
              ) : null}
            </div>
          </>
        )}
      </ParishDialog>

      {dialog === 'person' && person && member ? (
        <EditPersonDialog accessToken={accessToken} membershipId={membershipId} person={person} onClose={() => setDialog(null)} onSaved={handleSaved} />
      ) : null}
      {dialog === 'membership' && member ? (
        <EditMembershipDialog
          accessToken={accessToken}
          target={{ membershipId: member.membershipId, memberNumber: member.memberNumber, status: member.status, fullName: member.fullName, householdId: member.householdId, notes: member.notes }}
          households={households}
          onClose={() => setDialog(null)}
          onSaved={handleSaved}
        />
      ) : null}
      {dialog === 'profile' && profile && member ? (
        <EditParishProfileDialog accessToken={accessToken} profile={profile} memberName={member.fullName} onClose={() => setDialog(null)} onSaved={handleSaved} />
      ) : null}
      {dialog === 'confessor' && member ? (
        <AssignConfessorDialog
          accessToken={accessToken}
          membershipId={membershipId}
          memberName={member.fullName}
          memberPersonId={member.personId}
          current={overview?.confessor ?? null}
          onClose={() => setDialog(null)}
          onSaved={handleSaved}
        />
      ) : null}
      {dialog === 'unit' && member ? (
        <AssignUnitDialog accessToken={accessToken} membershipId={membershipId} memberName={member.fullName} onClose={() => setDialog(null)} onSaved={handleSaved} />
      ) : null}
      {dialog === 'status' && member ? (
        <ChangeStatusDialog
          accessToken={accessToken}
          target={{ membershipId: member.membershipId, memberNumber: member.memberNumber, status: member.status, fullName: member.fullName }}
          onClose={() => setDialog(null)}
          onSaved={handleSaved}
        />
      ) : null}
      {dialog === 'endUnit' && endTerm ? (
        <EndUnitDialog accessToken={accessToken} membershipId={membershipId} term={endTerm} onClose={() => { setDialog(null); setEndTerm(null); }} onSaved={handleSaved} />
      ) : null}
    </>
  );
}
