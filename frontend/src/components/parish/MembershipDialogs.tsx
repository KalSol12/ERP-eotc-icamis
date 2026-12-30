import { useEffect, useState, type FormEvent } from 'react';
import { getOrganizationData, saveParishData } from '../../api';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import { STATUS_OPTIONS, todayIso } from './helpers';
import type { MembershipStatus, MemberUnitAssignment, OrganizationUnitRow } from './types';

export type MembershipTarget = {
  membershipId: string;
  memberNumber: string;
  status: MembershipStatus;
  fullName?: string;
  householdId?: string | null;
  notes?: string | null;
};

type HouseholdOption = { id: string; householdNumber: string; name: string };

const NEXT_STATUS: Record<MembershipStatus, MembershipStatus> = {
  Active: 'Inactive',
  Inactive: 'Active',
  Transferred: 'Active',
  Deceased: 'Active',
};

export function EditMembershipDialog({ accessToken, target, households, onClose, onSaved }: {
  accessToken: string;
  target: MembershipTarget;
  households: HouseholdOption[];
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const memberNumber = String(data.get('memberNumber') ?? '').trim();
    if (!memberNumber) {
      setError('Enter the member number.');
      return;
    }
    const householdId = String(data.get('householdId') ?? '').trim() || null;
    const notes = String(data.get('notes') ?? '').trim() || null;
    setBusy(true);
    setError('');
    try {
      await saveParishData(`memberships/${target.membershipId}`, 'PUT', { memberNumber, householdId, notes }, accessToken);
      onSaved('Membership record updated.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to update the membership record.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="compact"
      title="Edit membership record"
      description={`Update the registry details of ${target.fullName ?? target.memberNumber}.`}
      contextDescription="Change the member number, household link or administrative notes."
      navSections={['Membership record']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field">
          <span>Member number</span>
          <input name="memberNumber" defaultValue={target.memberNumber} required maxLength={50} />
        </label>
        <label className="governance-field">
          <span>Household</span>
          <select name="householdId" defaultValue={target.householdId ?? ''}>
            <option value="">Not linked to a household</option>
            {households.map((household) => (
              <option key={household.id} value={household.id}>{household.householdNumber} — {household.name}</option>
            ))}
          </select>
        </label>
        <label className="governance-field registry-span-full">
          <span>Notes</span>
          <textarea name="notes" className="registry-textarea" rows={3} maxLength={2000} defaultValue={target.notes ?? ''} placeholder="Administrative notes about this membership record" />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'Save changes'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

export function ChangeStatusDialog({ accessToken, target, onClose, onSaved }: {
  accessToken: string;
  target: MembershipTarget;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [status, setStatus] = useState<MembershipStatus>(NEXT_STATUS[target.status] ?? 'Inactive');
  const [effectiveDate, setEffectiveDate] = useState(todayIso());
  const [reason, setReason] = useState('');
  const requiresReason = status !== 'Active';

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    if (status === target.status) {
      setError('Choose a different status for this membership.');
      return;
    }
    if (!effectiveDate) {
      setError('Select the effective date.');
      return;
    }
    if (requiresReason && !reason.trim()) {
      setError('Enter the reason for this status change.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      await saveParishData(`memberships/${target.membershipId}/status`, 'PUT', {
        status,
        effectiveDate,
        reason: reason.trim() || null,
      }, accessToken);
      onSaved(`Membership status changed to ${status}. The change is added to the history.`);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to change the membership status.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="compact"
      title="Record status change"
      description={`Change the parish standing of ${target.fullName ?? target.memberNumber}.`}
      contextDescription="Status changes are appended to the membership history; earlier records are never deleted."
      navSections={['Status change']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <div className="registry-span-full pp-info-strip">
          <span>Current status</span>
          <strong>{target.status}</strong>
        </div>
        <label className="governance-field">
          <span>New status</span>
          <select name="status" value={status} onChange={(event) => setStatus(event.target.value as MembershipStatus)}>
            {STATUS_OPTIONS.map((option) => (
              <option key={option} value={option} disabled={option === target.status}>{option}</option>
            ))}
          </select>
        </label>
        <label className="governance-field">
          <span>Effective date</span>
          <input name="effectiveDate" type="date" value={effectiveDate} onChange={(event) => setEffectiveDate(event.target.value)} required />
        </label>
        <label className="governance-field registry-span-full">
          <span>Reason {requiresReason ? <small className="registry-required-badge">Required</small> : null}</span>
          <textarea
            name="reason"
            className="registry-textarea"
            rows={3}
            maxLength={500}
            value={reason}
            onChange={(event) => setReason(event.target.value)}
            placeholder={requiresReason
              ? 'e.g. Transferred to Debre Libanos parish, or fell asleep in the Lord on …'
              : 'Optional note, for example “Returned to the parish”'}
          />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'Record status change'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

export function AssignUnitDialog({ accessToken, membershipId, memberName, onClose, onSaved }: {
  accessToken: string;
  membershipId: string;
  memberName?: string;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [units, setUnits] = useState<OrganizationUnitRow[]>([]);
  const [unitsLoading, setUnitsLoading] = useState(true);
  const [startDate, setStartDate] = useState(todayIso());

  useEffect(() => {
    let active = true;
    setUnitsLoading(true);
    void getOrganizationData<OrganizationUnitRow[]>('units', accessToken)
      .then((rows) => { if (active) setUnits(rows.filter((unit) => unit.isActive !== false)); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setUnitsLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const organizationUnitId = String(data.get('organizationUnitId') ?? '').trim();
    if (!organizationUnitId) {
      setError('Select an organization unit.');
      return;
    }
    if (!startDate) {
      setError('Select the start date.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      await saveParishData(`memberships/${membershipId}/units`, 'POST', { organizationUnitId, startDate }, accessToken);
      onSaved('Organization unit association recorded.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to associate the organization unit.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="compact"
      title="Associate organization unit"
      description={memberName ? `Link ${memberName} to a church organization unit.` : 'Link this member to a church organization unit.'}
      contextDescription="Unit associations come from the Organization module; the parish registry only links members to existing units."
      navSections={['Unit association']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field registry-span-full">
          <span>Organization unit</span>
          <select name="organizationUnitId" required defaultValue="" disabled={unitsLoading}>
            <option value="">{unitsLoading ? 'Loading organization units…' : 'Select organization unit'}</option>
            {units.map((unit) => (
              <option key={unit.id} value={unit.id}>
                {unit.code ? `${unit.code} — ` : ''}{unit.nameAm ? `${unit.name} (${unit.nameAm})` : unit.name}
              </option>
            ))}
          </select>
        </label>
        <label className="governance-field">
          <span>Start date</span>
          <input name="startDate" type="date" value={startDate} onChange={(event) => setStartDate(event.target.value)} required />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy || unitsLoading}>{busy ? 'Saving…' : 'Associate unit'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

export function EndUnitDialog({ accessToken, membershipId, term, onClose, onSaved }: {
  accessToken: string;
  membershipId: string;
  term: MemberUnitAssignment;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [endDate, setEndDate] = useState(todayIso());

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    if (!endDate) {
      setError('Select the end date.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      await saveParishData(`memberships/${membershipId}/units/${term.id}/end`, 'PUT', { endDate }, accessToken);
      onSaved('Organization unit assignment ended. The previous assignment is kept in history.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to end the assignment.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="compact"
      title="End unit assignment"
      description={`End the active assignment to ${term.unitName}.`}
      contextDescription="Ending an assignment records an end date instead of deleting the history."
      navSections={['End assignment']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <div className="registry-span-full pp-info-strip">
          <span>{term.unitCode ? `${term.unitCode} — ` : ''}{term.unitName}</span>
          <strong>Started {term.startDate}</strong>
        </div>
        <label className="governance-field">
          <span>End date</span>
          <input name="endDate" type="date" value={endDate} min={term.startDate} onChange={(event) => setEndDate(event.target.value)} required />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'End assignment'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}
