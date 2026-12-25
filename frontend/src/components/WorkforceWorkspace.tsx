import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getOrganizationData, getPeople, getWorkforceData, saveWorkforceData } from '../api';

type Props = { accessToken: string; permissions: string[] };
type Row = { id: string; [key: string]: unknown };
type TabId = 'employees' | 'contracts' | 'leave-requests' | 'leave-balances' | 'attendance' | 'salary-history';

const TABS: { id: TabId; label: string; page: string; columns: { key: string; label: string }[] }[] = [
  {
    id: 'employees',
    label: 'Employees',
    page: 'workforce.employees',
    columns: [
      { key: 'employeeNumber', label: 'Employee #' },
      { key: 'personId', label: 'Person' },
      { key: 'jobTitle', label: 'Job title' },
      { key: 'department', label: 'Department' },
      { key: 'status', label: 'Status' },
      { key: 'hireDate', label: 'Hire date' },
    ],
  },
  {
    id: 'contracts',
    label: 'Contracts',
    page: 'workforce.contracts',
    columns: [
      { key: 'contractNumber', label: 'Contract #' },
      { key: 'employeeId', label: 'Employee' },
      { key: 'type', label: 'Type' },
      { key: 'salary', label: 'Salary' },
      { key: 'startDate', label: 'Start' },
      { key: 'endDate', label: 'End' },
    ],
  },
  {
    id: 'leave-requests',
    label: 'Leave requests',
    page: 'workforce.leave',
    columns: [
      { key: 'requestNumber', label: 'Request #' },
      { key: 'employeeId', label: 'Employee' },
      { key: 'type', label: 'Type' },
      { key: 'startDate', label: 'Start' },
      { key: 'endDate', label: 'End' },
      { key: 'daysRequested', label: 'Days' },
      { key: 'status', label: 'Status' },
    ],
  },
  {
    id: 'leave-balances',
    label: 'Leave balances',
    page: 'workforce.leave',
    columns: [
      { key: 'employeeId', label: 'Employee' },
      { key: 'fiscalYear', label: 'Fiscal year' },
      { key: 'type', label: 'Type' },
      { key: 'accruedDays', label: 'Accrued' },
      { key: 'takenDays', label: 'Taken' },
      { key: 'remainingDays', label: 'Remaining' },
    ],
  },
  {
    id: 'attendance',
    label: 'Attendance',
    page: 'workforce.attendance',
    columns: [
      { key: 'employeeId', label: 'Employee' },
      { key: 'attendanceDate', label: 'Date' },
      { key: 'checkInTime', label: 'Check in' },
      { key: 'checkOutTime', label: 'Check out' },
      { key: 'hoursWorked', label: 'Hours' },
      { key: 'isOnLeave', label: 'On leave' },
    ],
  },
  {
    id: 'salary-history',
    label: 'Salary history',
    page: 'workforce.salary',
    columns: [
      { key: 'employeeId', label: 'Employee' },
      { key: 'previousSalary', label: 'Previous' },
      { key: 'newSalary', label: 'New salary' },
      { key: 'currency', label: 'Currency' },
      { key: 'effectiveDate', label: 'Effective' },
      { key: 'reason', label: 'Reason' },
    ],
  },
];

const EMPLOYMENT_STATUSES = ['Active', 'OnLeave', 'Suspended', 'Terminated', 'Resigned', 'Retired'];
const CONTRACT_TYPES = ['Permanent', 'FixedTerm', 'Contract', 'Probation', 'Internship'];
const LEAVE_TYPES = ['Annual', 'Sick', 'Maternity', 'Paternity', 'Compassionate', 'Study', 'Unpaid', 'Other'];

const clean = (v: FormDataEntryValue | null) => {
  const s = String(v ?? '').trim();
  return s === '' ? null : s;
};

export function WorkforceWorkspace({ accessToken, permissions }: Props) {
  const visible = TABS.filter((tab) => permissions.includes(`${tab.page}:View`));
  const [tab, setTab] = useState<TabId>(visible[0]?.id ?? 'employees');
  const selected = visible.find((t) => t.id === tab) ?? visible[0];
  const [rows, setRows] = useState<Row[]>([]);
  const [people, setPeople] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [positions, setPositions] = useState<Row[]>([]);
  const [employees, setEmployees] = useState<Row[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const tabId = selected?.id;

  useEffect(() => {
    if (!tabId) return;
    let active = true;
    setError('');
    void getWorkforceData<Row[]>(tabId, accessToken)
      .then((data) => { if (active) setRows(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    void getPeople(accessToken).then((d) => { if (active) setPeople(d); }).catch(() => {});
    void getOrganizationData<Row[]>('units', accessToken).then((d) => { if (active) setUnits(d); }).catch(() => {});
    void getOrganizationData<Row[]>('positions', accessToken).then((d) => { if (active) setPositions(d); }).catch(() => {});
    void getWorkforceData<Row[]>('employees', accessToken).then((d) => { if (active) setEmployees(d); }).catch(() => {});
    return () => { active = false; };
  }, [tabId, accessToken, revision]);

  function personName(id: unknown): string {
    return (people.find((p) => p.id === id)?.fullName as string) ?? String(id ?? '—');
  }

  function employeeLabel(id: unknown): string {
    const emp = employees.find((e) => e.id === id);
    if (!emp) return String(id ?? '—');
    return `${String(emp.employeeNumber)} — ${personName(emp.personId)}`;
  }

  function displayCell(key: string, row: Row): string {
    if (key === 'personId') return personName(row.personId);
    if (key === 'employeeId') return employeeLabel(row.employeeId);
    if (typeof row[key] === 'boolean') return row[key] ? 'Yes' : 'No';
    const val = row[key];
    return val === null || val === undefined || val === '' ? '—' : String(val);
  }

  async function save(path: string, method: 'POST' | 'PUT', body: object | null, msg: string) {
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await saveWorkforceData(path, method, body, accessToken);
      setShowForm(false);
      setNotice(msg);
      setRevision((n) => n + 1);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to save.');
    } finally {
      setBusy(false);
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    const d = new FormData(event.currentTarget);

    if (selected.id === 'employees') {
      await save('employees', 'POST', {
        employeeNumber: clean(d.get('employeeNumber')),
        personId: String(d.get('personId') ?? ''),
        organizationUnitId: clean(d.get('organizationUnitId')),
        positionId: clean(d.get('positionId')),
        status: String(d.get('status') ?? 'Active'),
        hireDate: String(d.get('hireDate') ?? ''),
        department: clean(d.get('department')),
        jobTitle: clean(d.get('jobTitle')),
        jobTitleAm: clean(d.get('jobTitleAm')),
        workEmail: clean(d.get('workEmail')),
        workPhone: clean(d.get('workPhone')),
      }, 'Employee saved.');
    } else if (selected.id === 'contracts') {
      await save('contracts', 'POST', {
        contractNumber: clean(d.get('contractNumber')),
        employeeId: String(d.get('employeeId') ?? ''),
        type: String(d.get('type') ?? 'Permanent'),
        startDate: String(d.get('startDate') ?? ''),
        endDate: clean(d.get('endDate')),
        salary: Number(d.get('salary') ?? 0),
        currency: clean(d.get('currency')) ?? 'ETB',
        salaryFrequency: clean(d.get('salaryFrequency')) ?? 'Monthly',
        hoursPerWeek: Number(d.get('hoursPerWeek') ?? 40),
        terms: clean(d.get('terms')),
      }, 'Contract saved.');
    } else if (selected.id === 'leave-requests') {
      await save('leave-requests', 'POST', {
        requestNumber: clean(d.get('requestNumber')),
        employeeId: String(d.get('employeeId') ?? ''),
        type: String(d.get('type') ?? 'Annual'),
        startDate: String(d.get('startDate') ?? ''),
        endDate: String(d.get('endDate') ?? ''),
        daysRequested: Number(d.get('daysRequested') ?? 1),
        reason: clean(d.get('reason')),
      }, 'Leave request submitted.');
    } else if (selected.id === 'leave-balances') {
      await save('leave-balances', 'PUT', {
        employeeId: String(d.get('employeeId') ?? ''),
        type: String(d.get('type') ?? 'Annual'),
        fiscalYear: String(d.get('fiscalYear') ?? '').trim(),
        accruedDays: Number(d.get('accruedDays') ?? 0),
        carriedForwardDays: Number(d.get('carriedForwardDays') ?? 0),
        takenDays: Number(d.get('takenDays') ?? 0),
      }, 'Leave balance saved.');
    } else if (selected.id === 'attendance') {
      await save('attendance', 'POST', {
        employeeId: String(d.get('employeeId') ?? ''),
        attendanceDate: String(d.get('attendanceDate') ?? ''),
        checkInTime: clean(d.get('checkInTime')),
        checkOutTime: clean(d.get('checkOutTime')),
        isOnLeave: d.get('isOnLeave') === 'on',
        notes: clean(d.get('notes')),
      }, 'Attendance saved.');
    } else if (selected.id === 'salary-history') {
      await save('salary-history', 'POST', {
        employeeId: String(d.get('employeeId') ?? ''),
        previousSalary: Number(d.get('previousSalary') ?? 0),
        newSalary: Number(d.get('newSalary') ?? 0),
        currency: clean(d.get('currency')) ?? 'ETB',
        effectiveDate: String(d.get('effectiveDate') ?? ''),
        reason: String(d.get('reason') ?? '').trim(),
        notes: clean(d.get('notes')),
      }, 'Salary change recorded.');
    }
  }

  if (!selected) return <p>No Workforce pages are available with your current permissions.</p>;
  const canCreate =
    permissions.includes(`${selected.page}:Create`)
    || (selected.id === 'leave-balances' && permissions.includes(`${selected.page}:Edit`));
  const canApproveLeave = permissions.includes('workforce.leave:Approve');
  const canRejectLeave = permissions.includes('workforce.leave:Reject');

  return (
    <div className="governance-workspace">
      <div className="governance-heading">
        <div>
          <p className="workspace-eyebrow">Workforce / HR</p>
          <h2>{selected.label}</h2>
        </div>
      </div>

      <nav className="governance-tabs" aria-label="Workforce sections">
        {visible.map((item) => (
          <button
            key={item.id}
            className={item.id === selected.id ? 'governance-tab is-active' : 'governance-tab'}
            onClick={() => { setTab(item.id); setShowForm(false); setError(''); setNotice(''); }}
          >
            {item.label}
          </button>
        ))}
      </nav>

      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}

      {canCreate && (
        <div>
          <button className="governance-primary" type="button" onClick={() => setShowForm((open) => !open)}>
            {showForm ? 'Hide form' : 'Add record'}
          </button>
        </div>
      )}

      {showForm && (
        <WorkspaceFormDialog title={`Add ${selected.label}`} section={selected.label} brand="Workforce" busy={busy} error={error} onClose={() => setShowForm(false)}><form className="governance-form" onSubmit={(e) => void submit(e)}>
          <h3>New {selected.label}</h3>
          {selected.id === 'employees' && (
            <>
              <label className="governance-field"><span>Employee # (blank = auto)</span><input name="employeeNumber" /></label>
              <label className="governance-field"><span>Person</span>
                <select name="personId" required defaultValue="">
                  <option value="">Select person</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Organization unit</span>
                <select name="organizationUnitId" defaultValue="">
                  <option value="">None</option>
                  {units.map((u) => <option key={u.id} value={u.id}>{String(u.name)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Position</span>
                <select name="positionId" defaultValue="">
                  <option value="">None</option>
                  {positions.map((p) => <option key={p.id} value={p.id}>{String(p.name)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Status</span>
                <select name="status" defaultValue="Active">
                  {EMPLOYMENT_STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Hire date</span><input name="hireDate" type="date" required /></label>
              <label className="governance-field"><span>Job title</span><input name="jobTitle" /></label>
              <label className="governance-field"><span>Job title (Amharic)</span><input name="jobTitleAm" /></label>
              <label className="governance-field"><span>Department</span><input name="department" /></label>
              <label className="governance-field"><span>Work phone</span><input name="workPhone" /></label>
              <label className="governance-field"><span>Work email</span><input name="workEmail" type="email" /></label>
            </>
          )}

          {selected.id === 'contracts' && (
            <>
              <label className="governance-field"><span>Contract # (blank = auto)</span><input name="contractNumber" /></label>
              <label className="governance-field"><span>Employee</span>
                <select name="employeeId" required defaultValue="">
                  <option value="">Select employee</option>
                  {employees.map((e) => <option key={e.id} value={e.id}>{employeeLabel(e.id)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Type</span>
                <select name="type" defaultValue="Permanent">
                  {CONTRACT_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Start date</span><input name="startDate" type="date" required /></label>
              <label className="governance-field"><span>End date</span><input name="endDate" type="date" /></label>
              <label className="governance-field"><span>Salary</span><input name="salary" type="number" step="0.01" min={0} required /></label>
              <label className="governance-field"><span>Currency</span><input name="currency" defaultValue="ETB" /></label>
              <label className="governance-field"><span>Hours / week</span><input name="hoursPerWeek" type="number" step="0.5" min={1} defaultValue="40" /></label>
            </>
          )}

          {selected.id === 'leave-requests' && (
            <>
              <label className="governance-field"><span>Request # (blank = auto)</span><input name="requestNumber" /></label>
              <label className="governance-field"><span>Employee</span>
                <select name="employeeId" required defaultValue="">
                  <option value="">Select employee</option>
                  {employees.map((e) => <option key={e.id} value={e.id}>{employeeLabel(e.id)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Leave type</span>
                <select name="type" defaultValue="Annual">
                  {LEAVE_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Start date</span><input name="startDate" type="date" required /></label>
              <label className="governance-field"><span>End date</span><input name="endDate" type="date" required /></label>
              <label className="governance-field"><span>Days requested</span><input name="daysRequested" type="number" step="0.5" min={0.5} defaultValue="1" required /></label>
              <label className="governance-field"><span>Reason</span><input name="reason" /></label>
            </>
          )}

          {selected.id === 'leave-balances' && (
            <>
              <label className="governance-field"><span>Employee</span>
                <select name="employeeId" required defaultValue="">
                  <option value="">Select employee</option>
                  {employees.map((e) => <option key={e.id} value={e.id}>{employeeLabel(e.id)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Leave type</span>
                <select name="type" defaultValue="Annual">
                  {LEAVE_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Fiscal year (e.g. 2018)</span><input name="fiscalYear" required /></label>
              <label className="governance-field"><span>Accrued days</span><input name="accruedDays" type="number" step="0.5" min={0} required /></label>
              <label className="governance-field"><span>Carried forward</span><input name="carriedForwardDays" type="number" step="0.5" min={0} defaultValue="0" /></label>
              <label className="governance-field"><span>Taken days</span><input name="takenDays" type="number" step="0.5" min={0} defaultValue="0" /></label>
            </>
          )}

          {selected.id === 'attendance' && (
            <>
              <label className="governance-field"><span>Employee</span>
                <select name="employeeId" required defaultValue="">
                  <option value="">Select employee</option>
                  {employees.map((e) => <option key={e.id} value={e.id}>{employeeLabel(e.id)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Date</span><input name="attendanceDate" type="date" required /></label>
              <label className="governance-field"><span>Check-in</span><input name="checkInTime" type="time" /></label>
              <label className="governance-field"><span>Check-out</span><input name="checkOutTime" type="time" /></label>
              <label className="governance-checkbox"><input name="isOnLeave" type="checkbox" /> On leave</label>
              <label className="governance-field"><span>Notes</span><input name="notes" /></label>
            </>
          )}

          {selected.id === 'salary-history' && (
            <>
              <label className="governance-field"><span>Employee</span>
                <select name="employeeId" required defaultValue="">
                  <option value="">Select employee</option>
                  {employees.map((e) => <option key={e.id} value={e.id}>{employeeLabel(e.id)}</option>)}
                </select>
              </label>
              <label className="governance-field"><span>Previous salary</span><input name="previousSalary" type="number" step="0.01" min={0} required /></label>
              <label className="governance-field"><span>New salary</span><input name="newSalary" type="number" step="0.01" min={0} required /></label>
              <label className="governance-field"><span>Currency</span><input name="currency" defaultValue="ETB" /></label>
              <label className="governance-field"><span>Effective date</span><input name="effectiveDate" type="date" required /></label>
              <label className="governance-field"><span>Reason</span><input name="reason" required /></label>
            </>
          )}

          <div className="registry-actions-row registry-span-full">
            <button className="governance-primary" disabled={busy}>Save</button>
            <button className="governance-action" type="button" onClick={() => setShowForm(false)}>Cancel</button>
          </div>
        </form></WorkspaceFormDialog>
      )}

      <RecordTable key={selected.id}><table className="governance-table">
          <thead>
            <tr>
              {selected.columns.map((c) => <th key={c.key}>{c.label}</th>)}
              {selected.id === 'leave-requests' && <th>Actions</th>}
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.id}>
                {selected.columns.map((c) => <td key={c.key}>{displayCell(c.key, row)}</td>)}
                {selected.id === 'leave-requests' && (
                  <td>
                    {String(row.status) === 'Pending' && (
                      <div className="registry-actions-row">
                        {canApproveLeave && (
                          <button className="governance-action" disabled={busy}
                            onClick={() => void save(`leave-requests/${row.id}/approve`, 'POST', {}, 'Leave approved.')}>
                            Approve
                          </button>
                        )}
                        {canRejectLeave && (
                          <button className="governance-action is-destructive" disabled={busy}
                            onClick={() => void save(`leave-requests/${row.id}/reject`, 'POST', {}, 'Leave rejected.')}>
                            Reject
                          </button>
                        )}
                      </div>
                    )}
                  </td>
                )}
              </tr>
            ))}
            {!rows.length && (
              <tr>
                <td className="governance-empty" colSpan={selected.columns.length + (selected.id === 'leave-requests' ? 1 : 0)}>
                  No records found.
                </td>
              </tr>
            )}
          </tbody>
        </table></RecordTable>
    </div>
  );
}
