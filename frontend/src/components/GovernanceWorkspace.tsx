import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormPanel } from './ui/WorkspaceFormDialog';
import { useEffect, useMemo, useState, type FormEvent } from 'react';
import {
  archiveGovernanceItem,
  createGovernanceItem,
  getGovernanceData,
  runGovernanceAction,
  updateGovernanceItem,
} from '../api';

type Props = {
  accessToken: string;
  permissions: string[];
};

type Row = Record<string, unknown> & { id?: string };

const sections = [
  { id: 'councils', label: 'Councils', path: '/api/governance/councils', page: 'org.committees', columns: ['code', 'name', 'nameAm', 'organizationUnitId'] },
  { id: 'policies', label: 'Policies', path: '/api/governance/policies', page: 'governance.policies', columns: ['code', 'title', 'version', 'status', 'effectiveDate', 'expiryDate'] },
  { id: 'meetings', label: 'Meetings', path: '/api/governance/meetings', page: 'governance.meetings', columns: ['code', 'title', 'meetingDate', 'status', 'location', 'decisionCount'] },
  { id: 'decisions', label: 'Decisions', path: '/api/governance/meetings', page: 'governance.decisions', columns: ['code', 'title', 'sequence', 'votingResult', 'votesInFavor', 'votesAgainst', 'actionCompleted'] },
  { id: 'compliance', label: 'Compliance', path: '/api/governance/compliance', page: 'governance.compliance', columns: ['code', 'title', 'status', 'dueDate', 'nextDueDate', 'responsiblePersonId'] },
  { id: 'correspondence', label: 'Correspondence', path: '/api/governance/correspondence', page: 'governance.correspondence', columns: ['referenceNumber', 'direction', 'subject', 'correspondenceDate', 'status', 'sender', 'recipient'] },
  { id: 'records', label: 'Records', path: '/api/governance/records', page: 'governance.records', columns: ['code', 'title', 'recordType', 'recordDate', 'storageReference', 'retentionUntilDate'] },
] as const;

type SectionId = typeof sections[number]['id'];

const createLabels: Record<Exclude<SectionId, 'councils'>, string> = {
  policies: 'policy',
  meetings: 'meeting',
  decisions: 'decision',
  compliance: 'compliance requirement',
  correspondence: 'correspondence entry',
  records: 'record',
};

const labels: Record<string, string> = {
  code: 'Code',
  title: 'Title',
  version: 'Version',
  status: 'Status',
  effectiveDate: 'Effective date',
  expiryDate: 'Expiry date',
  meetingDate: 'Meeting date',
  location: 'Location',
  decisionCount: 'Decisions',
  sequence: 'Sequence',
  votingResult: 'Voting result',
  votesInFavor: 'In favor',
  votesAgainst: 'Against',
  actionCompleted: 'Action completed',
  dueDate: 'Due date',
  nextDueDate: 'Next due date',
  responsiblePersonId: 'Responsible person ID',
  referenceNumber: 'Reference',
  direction: 'Direction',
  subject: 'Subject',
  correspondenceDate: 'Date',
  sender: 'Sender',
  recipient: 'Recipient',
  recordType: 'Record type',
  recordDate: 'Record date',
  storageReference: 'Document reference',
  retentionUntilDate: 'Retention until',
  name: 'Name',
  nameAm: 'Name (Amharic)',
  organizationUnitId: 'Organization unit ID',
};

function display(value: unknown): string {
  if (value === null || value === undefined || value === '') return '—';
  if (typeof value === 'boolean') return value ? 'Yes' : 'No';
  return String(value);
}

function inputValue(form: FormData, name: string): string {
  return String(form.get(name) ?? '').trim();
}

function fieldDefault(value: unknown, type: string): string | undefined {
  if (value === null || value === undefined) return undefined;
  const formatted = String(value);
  return type === 'time' ? formatted.slice(0, 5) : formatted;
}

function requiredField(label: string, name: string, type = 'text', value?: unknown) {
  return (
    <label className="governance-field" key={name}>
      <span>{label}</span>
      <input name={name} type={type} defaultValue={fieldDefault(value, type)} required />
    </label>
  );
}

function optionalField(label: string, name: string, type = 'text', value?: unknown) {
  return (
    <label className="governance-field" key={name}>
      <span>{label}</span>
      <input name={name} type={type} defaultValue={fieldDefault(value, type)} />
    </label>
  );
}

function checkboxField(label: string, name: string, checked: boolean) {
  return (
    <label className="governance-checkbox" key={name}>
      <input name={name} type="checkbox" defaultChecked={checked} />
      <span>{label}</span>
    </label>
  );
}

export function GovernanceWorkspace({ accessToken, permissions }: Props) {
  const allowedSections = useMemo(
    () => sections.filter((section) => permissions.includes(`${section.page}:View`)),
    [permissions],
  );
  const [active, setActive] = useState<SectionId | null>(null);
  const [rows, setRows] = useState<Row[]>([]);
  const [meetings, setMeetings] = useState<Row[]>([]);
  const [meetingId, setMeetingId] = useState('');
  const [editingItem, setEditingItem] = useState<Row | null>(null);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    if (!active && allowedSections.length > 0) setActive(allowedSections[0].id);
    if (active && !allowedSections.some((section) => section.id === active)) {
      setActive(allowedSections[0]?.id ?? null);
    }
  }, [active, allowedSections]);

  useEffect(() => {
    let current = true;
    setError(null);
    setNotice(null);
    setRows([]);
    if (!active) {
      setRows([]);
      return () => { current = false; };
    }

    const section = sections.find((item) => item.id === active);
    if (!section) return () => { current = false; };
    setLoading(true);

    const load = async () => {
      try {
        if (active === 'decisions') {
          const meetingList = await getGovernanceData<Row[]>('/api/governance/meetings', accessToken);
          if (!current) return;
          setMeetings(meetingList);
          const selectedMeetingId = meetingId || meetingList[0]?.id || '';
          if (!meetingId && selectedMeetingId) setMeetingId(selectedMeetingId);
          const decisions = selectedMeetingId
            ? await getGovernanceData<Row[]>(
              `/api/governance/meetings/${selectedMeetingId}/decisions`,
              accessToken,
            )
            : [];
          if (current) setRows(decisions);
        } else {
          const items = await getGovernanceData<Row[]>(section.path, accessToken);
          if (current) setRows(items);
        }
      } catch (loadError) {
        if (current) setError(loadError instanceof Error ? loadError.message : 'Unable to load Governance data.');
      } finally {
        if (current) setLoading(false);
      }
    };

    void load();
    return () => { current = false; };
  }, [active, accessToken, meetingId]);

  const selected = sections.find((section) => section.id === active);
  const can = (page: string, action: string) => permissions.includes(`${page}:${action}`);
  const canCreate = selected !== undefined && active !== 'councils' && can(selected.page, 'Create');
  const canEdit = selected !== undefined && active !== 'councils' && can(selected.page, 'Edit');
  const showEditColumn = Boolean(selected && active !== 'councils' && canEdit);
  const showDeleteColumn = Boolean(selected && active !== 'councils' && can(selected.page, 'Delete'));
  const showWorkflowColumn = active === 'policies' && can('governance.policies', 'Edit');
  const actionColumnCount = Number(showEditColumn) + Number(showDeleteColumn) + Number(showWorkflowColumn);

  async function refresh() {
    if (!active) return;
    const section = sections.find((item) => item.id === active);
    if (!section) return;
    if (active === 'decisions') {
      if (!meetingId) {
        setRows([]);
        return;
      }
      setRows(await getGovernanceData<Row[]>(
        `/api/governance/meetings/${meetingId}/decisions`,
        accessToken,
      ));
      return;
    }
    setRows(await getGovernanceData<Row[]>(section.path, accessToken));
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!active || active === 'councils') return;
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    const value = inputValue;
    let path = '';
    let body: Record<string, unknown> = {};

    switch (active) {
      case 'policies':
        path = '/api/governance/policies';
        body = {
          code: value(form, 'code'),
          title: value(form, 'title'),
          titleAm: value(form, 'titleAm') || null,
          description: value(form, 'description') || null,
          version: Number(value(form, 'version') || 1),
          effectiveDate: value(form, 'effectiveDate') || null,
          expiryDate: value(form, 'expiryDate') || null,
          supersedesPolicyId: value(form, 'supersedesPolicyId') || null,
          notes: value(form, 'notes') || null,
        };
        break;
      case 'meetings':
        const startTime = value(form, 'startTime');
        const endTime = value(form, 'endTime');
        path = '/api/governance/meetings';
        body = {
          code: value(form, 'code'),
          title: value(form, 'title'),
          titleAm: value(form, 'titleAm') || null,
          meetingDate: value(form, 'meetingDate'),
          startTime: startTime ? `${startTime}:00` : null,
          endTime: endTime ? `${endTime}:00` : null,
          location: value(form, 'location') || null,
          locationAm: value(form, 'locationAm') || null,
          agenda: value(form, 'agenda') || null,
          minutes: value(form, 'minutes') || null,
          organizationUnitId: value(form, 'organizationUnitId') || null,
          committeeId: value(form, 'committeeId') || null,
          calledByPersonId: value(form, 'calledByPersonId') || null,
          status: value(form, 'status') || 'Scheduled',
        };
        break;
      case 'decisions':
        if (!meetingId) {
          setError('Create a meeting before recording a decision.');
          return;
        }
        path = `/api/governance/meetings/${meetingId}/decisions`;
        body = {
          code: value(form, 'code'),
          title: value(form, 'title'),
          titleAm: value(form, 'titleAm') || null,
          sequence: Number(value(form, 'sequence')),
          description: value(form, 'description') || null,
          decisionText: value(form, 'decisionText'),
          votingResult: value(form, 'votingResult'),
          votesInFavor: Number(value(form, 'votesInFavor') || 0),
          votesAgainst: Number(value(form, 'votesAgainst') || 0),
          abstentions: Number(value(form, 'abstentions') || 0),
          proposedByPersonId: value(form, 'proposedByPersonId') || null,
          secondedByPersonId: value(form, 'secondedByPersonId') || null,
          requiresAction: form.has('requiresAction'),
          actionAssignedToPersonId: value(form, 'actionAssignedToPersonId') || null,
          actionDueDate: value(form, 'actionDueDate') || null,
          actionCompleted: form.has('actionCompleted'),
        };
        break;
      case 'compliance':
        path = '/api/governance/compliance';
        body = {
          code: value(form, 'code'),
          title: value(form, 'title'),
          titleAm: value(form, 'titleAm') || null,
          requirement: value(form, 'requirement'),
          description: value(form, 'description') || null,
          policyId: value(form, 'policyId') || null,
          organizationUnitId: value(form, 'organizationUnitId') || null,
          dueDate: value(form, 'dueDate'),
          status: value(form, 'status') || 'NotStarted',
          compliedDate: value(form, 'compliedDate') || null,
          responsiblePersonId: value(form, 'responsiblePersonId') || null,
          evidence: value(form, 'evidence') || null,
          notes: value(form, 'notes') || null,
          recurrenceFrequency: value(form, 'recurrenceFrequency') || null,
          nextDueDate: value(form, 'nextDueDate') || null,
        };
        break;
      case 'correspondence':
        path = '/api/governance/correspondence';
        body = {
          referenceNumber: value(form, 'referenceNumber'),
          direction: value(form, 'direction'),
          subject: value(form, 'subject'),
          correspondenceDate: value(form, 'correspondenceDate'),
          sender: value(form, 'sender') || null,
          recipient: value(form, 'recipient') || null,
          organizationUnitId: value(form, 'organizationUnitId') || null,
          assignedToPersonId: value(form, 'assignedToPersonId') || null,
          summary: value(form, 'summary') || null,
          documentReference: value(form, 'documentReference') || null,
          status: value(form, 'status')
            || (value(form, 'direction') === 'Incoming' ? 'Received' : 'Draft'),
        };
        break;
      case 'records':
        path = '/api/governance/records';
        body = {
          code: value(form, 'code'),
          title: value(form, 'title'),
          recordType: value(form, 'recordType'),
          recordDate: value(form, 'recordDate'),
          organizationUnitId: value(form, 'organizationUnitId') || null,
          storageReference: value(form, 'storageReference') || null,
          retentionUntilDate: value(form, 'retentionUntilDate') || null,
          description: value(form, 'description') || null,
        };
        break;
    }

    body = { ...(editingItem ?? {}), ...body };
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      if (editingItem?.id) {
        const updatePath = active === 'decisions'
          ? `/api/governance/decisions/${editingItem.id}`
          : `${path}/${editingItem.id}`;
        await updateGovernanceItem(updatePath, body, accessToken);
      } else {
        await createGovernanceItem(path, body, accessToken);
      }
      formElement.reset();
      setEditingItem(null);
      setNotice('Saved successfully.');
      try {
        await refresh();
      } catch {
        setError('The item was saved, but the list could not be refreshed. Select the section again to reload it.');
      }
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : 'Unable to save this item.');
    } finally {
      setSaving(false);
    }
  }

  async function runAction(action: () => Promise<void>, successMessage: string) {
    setError(null);
    setNotice(null);
    try {
      await action();
      setNotice(successMessage);
      try {
        await refresh();
      } catch {
        setError('The action completed, but the list could not be refreshed. Select another section and return to reload it.');
      }
    } catch (actionError) {
      setError(actionError instanceof Error ? actionError.message : 'The requested action failed.');
    }
  }

  if (allowedSections.length === 0) {
    return <p className="governance-muted">Your account has no Governance page permissions.</p>;
  }

  return (
    <div className="governance-workspace">
      <div className="governance-heading">
        <div>
          <p className="workspace-eyebrow">Governance &amp; Administration</p>
          <h2>{selected?.label ?? 'Governance'}</h2>
        </div>
        <p>Manage council activity, policies, correspondence, compliance, and records.</p>
      </div>

      <nav className="governance-tabs" aria-label="Governance sections">
        {allowedSections.map((section) => (
          <button
            key={section.id}
            className={active === section.id ? 'governance-tab is-active' : 'governance-tab'}
            type="button"
            aria-current={active === section.id ? 'page' : undefined}
            onClick={() => { setEditingItem(null); setActive(section.id); }}
          >
            {section.label}
          </button>
        ))}
      </nav>

      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}

      {active === 'decisions' && (
        <label className="governance-field governance-meeting-picker">
          <span>Meeting</span>
          <select value={meetingId} onChange={(event) => { setEditingItem(null); setMeetingId(event.target.value); }}>
            <option value="">Select a meeting</option>
            {meetings.map((meeting) => (
              <option key={meeting.id} value={meeting.id}>{display(meeting.title)} — {display(meeting.meetingDate)}</option>
            ))}
          </select>
        </label>
      )}

      {(canCreate || editingItem !== null) && (
        <WorkspaceFormPanel title={active === "decisions" ? "Record a decision" : `Add ${createLabels[active as Exclude<SectionId, "councils">]}`} section={selected?.label ?? "Governance"} brand="Governance" busy={saving} error={error ?? ""} editing={Boolean(editingItem)} saved={notice} onClose={() => setEditingItem(null)}><form key={editingItem?.id ?? `${active}-new`} className="governance-form" onSubmit={(event) => void submit(event)}>
          <h3>
            {editingItem ? `Edit ${createLabels[active as Exclude<SectionId, 'councils'>]}`
              : active === 'decisions' ? 'Record a decision'
                : `Add ${createLabels[active as Exclude<SectionId, 'councils'>]}`}
          </h3>
          {active === 'policies' && (
            <>
              {requiredField('Code', 'code', 'text', editingItem?.code)}
              {requiredField('Title', 'title', 'text', editingItem?.title)}
              {optionalField('Title (Amharic)', 'titleAm', 'text', editingItem?.titleAm)}
              {requiredField('Version', 'version', 'number', editingItem?.version ?? 1)}
              {optionalField('Effective date', 'effectiveDate', 'date', editingItem?.effectiveDate)}
              {optionalField('Expiry date', 'expiryDate', 'date', editingItem?.expiryDate)}
              {optionalField('Supersedes policy ID', 'supersedesPolicyId', 'text', editingItem?.supersedesPolicyId)}
              {optionalField('Description', 'description', 'text', editingItem?.description)}
              {optionalField('Notes', 'notes', 'text', editingItem?.notes)}
            </>
          )}
          {active === 'meetings' && (
            <>
              {requiredField('Code', 'code', 'text', editingItem?.code)}
              {requiredField('Title', 'title', 'text', editingItem?.title)}
              {optionalField('Title (Amharic)', 'titleAm', 'text', editingItem?.titleAm)}
              {requiredField('Meeting date', 'meetingDate', 'date', editingItem?.meetingDate)}
              {optionalField('Start time', 'startTime', 'time', editingItem?.startTime)}
              {optionalField('End time', 'endTime', 'time', editingItem?.endTime)}
              {optionalField('Location', 'location', 'text', editingItem?.location)}
              {optionalField('Location (Amharic)', 'locationAm', 'text', editingItem?.locationAm)}
              <label className="governance-field">
                <span>Status</span>
                <select name="status" defaultValue={String(editingItem?.status ?? 'Scheduled')}>
                  <option>Scheduled</option>
                  <option>InProgress</option>
                  <option>Completed</option>
                  <option>Cancelled</option>
                </select>
              </label>
              {optionalField('Organization unit ID', 'organizationUnitId', 'text', editingItem?.organizationUnitId)}
              {optionalField('Council ID', 'committeeId', 'text', editingItem?.committeeId)}
              {optionalField('Called by person ID', 'calledByPersonId', 'text', editingItem?.calledByPersonId)}
              {optionalField('Agenda', 'agenda', 'text', editingItem?.agenda)}
              {optionalField('Minutes', 'minutes', 'text', editingItem?.minutes)}
            </>
          )}
          {active === 'decisions' && (
            <>
              {requiredField('Code', 'code', 'text', editingItem?.code)}
              {requiredField('Title', 'title', 'text', editingItem?.title)}
              {optionalField('Title (Amharic)', 'titleAm', 'text', editingItem?.titleAm)}
              {requiredField('Sequence', 'sequence', 'number', editingItem?.sequence)}
              {optionalField('Description', 'description', 'text', editingItem?.description)}
              {requiredField('Decision text', 'decisionText', 'text', editingItem?.decisionText)}
              <label className="governance-field">
                <span>Voting result</span>
                <select name="votingResult" defaultValue={String(editingItem?.votingResult ?? 'Unanimous')}>
                  <option>Unanimous</option>
                  <option>Majority</option>
                  <option>Consensus</option>
                  <option>Tie</option>
                </select>
              </label>
              {requiredField('Votes in favor', 'votesInFavor', 'number', editingItem?.votesInFavor ?? 0)}
              {requiredField('Votes against', 'votesAgainst', 'number', editingItem?.votesAgainst ?? 0)}
              {requiredField('Abstentions', 'abstentions', 'number', editingItem?.abstentions ?? 0)}
              {optionalField('Proposed by person ID', 'proposedByPersonId', 'text', editingItem?.proposedByPersonId)}
              {optionalField('Seconded by person ID', 'secondedByPersonId', 'text', editingItem?.secondedByPersonId)}
              {optionalField('Action assigned to person ID', 'actionAssignedToPersonId', 'text', editingItem?.actionAssignedToPersonId)}
              {optionalField('Action due date', 'actionDueDate', 'date', editingItem?.actionDueDate)}
              {checkboxField('Requires action', 'requiresAction', Boolean(editingItem?.requiresAction))}
              {checkboxField('Action completed', 'actionCompleted', Boolean(editingItem?.actionCompleted))}
            </>
          )}
          {active === 'compliance' && (
            <>
              {requiredField('Code', 'code', 'text', editingItem?.code)}
              {requiredField('Title', 'title', 'text', editingItem?.title)}
              {optionalField('Title (Amharic)', 'titleAm', 'text', editingItem?.titleAm)}
              {requiredField('Requirement', 'requirement', 'text', editingItem?.requirement)}
              {optionalField('Description', 'description', 'text', editingItem?.description)}
              {optionalField('Policy ID', 'policyId', 'text', editingItem?.policyId)}
              {optionalField('Organization unit ID', 'organizationUnitId', 'text', editingItem?.organizationUnitId)}
              <label className="governance-field">
                <span>Status</span>
                <select name="status" defaultValue={String(editingItem?.status ?? 'NotStarted')}>
                  <option>NotStarted</option>
                  <option>InProgress</option>
                  <option>Compliant</option>
                  <option>NonCompliant</option>
                  <option>Waived</option>
                </select>
              </label>
              {requiredField('Due date', 'dueDate', 'date', editingItem?.dueDate)}
              {optionalField('Complied date', 'compliedDate', 'date', editingItem?.compliedDate)}
              {optionalField('Responsible person ID', 'responsiblePersonId', 'text', editingItem?.responsiblePersonId)}
              {optionalField('Evidence', 'evidence', 'text', editingItem?.evidence)}
              {optionalField('Notes', 'notes', 'text', editingItem?.notes)}
              {optionalField('Recurrence frequency', 'recurrenceFrequency', 'text', editingItem?.recurrenceFrequency)}
              {optionalField('Next due date', 'nextDueDate', 'date', editingItem?.nextDueDate)}
            </>
          )}
          {active === 'correspondence' && (
            <>
              {requiredField('Reference number', 'referenceNumber', 'text', editingItem?.referenceNumber)}
              <label className="governance-field">
                <span>Direction</span>
                <select name="direction" defaultValue={String(editingItem?.direction ?? 'Incoming')}>
                  <option>Incoming</option>
                  <option>Outgoing</option>
                </select>
              </label>
              {requiredField('Subject', 'subject', 'text', editingItem?.subject)}
              {requiredField('Date', 'correspondenceDate', 'date', editingItem?.correspondenceDate)}
              {optionalField('Sender', 'sender', 'text', editingItem?.sender)}
              {optionalField('Recipient', 'recipient', 'text', editingItem?.recipient)}
              <label className="governance-field">
                <span>Status</span>
                <select name="status" defaultValue={String(editingItem?.status ?? 'Received')}>
                  <option>Draft</option>
                  <option>Received</option>
                  <option>Sent</option>
                  <option>Archived</option>
                </select>
              </label>
              {optionalField('Organization unit ID', 'organizationUnitId', 'text', editingItem?.organizationUnitId)}
              {optionalField('Assigned to person ID', 'assignedToPersonId', 'text', editingItem?.assignedToPersonId)}
              {optionalField('Summary', 'summary', 'text', editingItem?.summary)}
              {optionalField('Document reference', 'documentReference', 'text', editingItem?.documentReference)}
            </>
          )}
          {active === 'records' && (
            <>
              {requiredField('Code', 'code', 'text', editingItem?.code)}
              {requiredField('Title', 'title', 'text', editingItem?.title)}
              {requiredField('Record type', 'recordType', 'text', editingItem?.recordType)}
              {requiredField('Record date', 'recordDate', 'date', editingItem?.recordDate)}
              {optionalField('Organization unit ID', 'organizationUnitId', 'text', editingItem?.organizationUnitId)}
              {optionalField('Storage reference', 'storageReference', 'text', editingItem?.storageReference)}
              {optionalField('Retention until', 'retentionUntilDate', 'date', editingItem?.retentionUntilDate)}
              {optionalField('Description', 'description', 'text', editingItem?.description)}
            </>
          )}
          <button className="governance-primary" type="submit" disabled={saving}>
            {saving ? 'Saving…' : editingItem ? 'Update' : 'Save'}
          </button>
          {editingItem && (
            <button className="governance-action" type="button" onClick={() => setEditingItem(null)}>
              Cancel
            </button>
          )}
        </form></WorkspaceFormPanel>
      )}

      <>
        {loading ? (
          <p role="status">Loading…</p>
        ) : (
          <RecordTable key={active}><table className="governance-table">
            <thead>
              <tr>
                {(selected?.columns ?? []).map((column) => <th key={column}>{labels[column] ?? column}</th>)}
                {showWorkflowColumn && <th>Workflow</th>}
                {showEditColumn && <th>Edit</th>}
                {showDeleteColumn && <th>Actions</th>}
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => {
                const archivePath = active === 'decisions'
                  ? `/api/governance/decisions/${row.id}`
                  : `${selected?.path}/${row.id}`;
                return (
                <tr key={String(row.id)}>
                  {(selected?.columns ?? []).map((column) => <td key={column}>{display(row[column])}</td>)}
                  {active === 'policies' && can('governance.policies', 'Edit') && (
                    <td>
                      {row.status === 'Draft' && can('governance.policies', 'Edit') && (
                        <button
                          className="governance-action"
                          type="button"
                          onClick={() => void runAction(
                            () => runGovernanceAction(`/api/governance/policies/${row.id}/submit`, accessToken),
                            'Policy submitted for approval.',
                          )}
                        >
                          Submit
                        </button>
                      )}
                      {row.status === 'PendingApproval' && can('governance.policies', 'Approve') && (
                        <button
                          className="governance-action"
                          type="button"
                          onClick={() => void runAction(
                            () => runGovernanceAction(`/api/governance/policies/${row.id}/approve`, accessToken),
                            'Policy approved.',
                          )}
                        >
                          Approve
                        </button>
                      )}
                    </td>
                  )}
                  {showEditColumn && (
                    <td>
                      {!(active === 'policies'
                        && ['Approved', 'Superseded', 'Archived'].includes(String(row.status))) && (
                        <button
                          className="governance-action"
                          type="button"
                          onClick={() => { setError(null); setNotice(null); setEditingItem(row); }}
                        >
                          Edit
                        </button>
                      )}
                    </td>
                  )}
                  {showDeleteColumn && selected && (
                    <td>
                      <button
                        className="governance-action is-destructive"
                        type="button"
                        onClick={() => void runAction(
                          () => archiveGovernanceItem(archivePath, accessToken),
                          'Item archived.',
                        )}
                      >
                        Archive
                      </button>
                    </td>
                  )}
                </tr>
                );
              })}
              {rows.length === 0 && !loading && (
                <tr><td className="governance-empty" colSpan={(selected?.columns.length ?? 1) + actionColumnCount}>No records found.</td></tr>
              )}
            </tbody>
          </table></RecordTable>
        )}
      </>
    </div>
  );
}
