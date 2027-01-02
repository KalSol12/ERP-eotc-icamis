import { useEffect, useState, type FormEvent } from 'react';
import { getPeople, saveParishResult } from '../../api';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import { GENDER_OPTIONS, MARITAL_OPTIONS, STATUS_OPTIONS, todayIso } from './helpers';
import { MemberPicker, type PickedPerson } from './MemberPicker';
import type { HouseholdSummary, MembershipStatus, PersonListRow } from './types';

type Props = {
  accessToken: string;
  households: HouseholdSummary[];
  initialHouseholdId?: string;
  onClose: () => void;
  onSaved: (notice: string) => void;
};

type RegisteredMember = { membershipId: string; personId: string; memberNumber: string; fullName: string };

export function MemberRegistrationDialog({ accessToken, households, initialHouseholdId, onClose, onSaved }: Props) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [people, setPeople] = useState<PersonListRow[]>([]);
  const [peopleAvailable, setPeopleAvailable] = useState(true);
  const [personId, setPersonId] = useState('');
  const [status, setStatus] = useState<MembershipStatus>('Active');
  const [memberNumber, setMemberNumber] = useState('');
  const [joinedDate, setJoinedDate] = useState(todayIso());
  const [endedDate, setEndedDate] = useState('');
  const [confessor, setConfessor] = useState<PickedPerson | null>(null);

  useEffect(() => {
    let active = true;
    void getPeople(accessToken)
      .then((rows) => { if (active) setPeople(rows); })
      .catch(() => { if (active) setPeopleAvailable(false); });
    return () => { active = false; };
  }, [accessToken]);

  const selectedPerson = people.find((person) => person.id === personId) ?? null;

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    const fullName = value('fullName');
    if (!fullName) {
      setError('Enter the full name.');
      return;
    }
    const nationalId = value('nationalId');
    if (!selectedPerson && !nationalId) {
      setError('Enter the National ID / Fayda number.');
      return;
    }
    if (!joinedDate) {
      setError('Select the joined date.');
      return;
    }
    if (status !== 'Active' && (!endedDate || endedDate < joinedDate)) {
      setError('A non-active membership needs an ended date on or after the joined date.');
      return;
    }
    const baptismDate = value('baptismDate');
    if (baptismDate && value('dateOfBirth') && baptismDate < value('dateOfBirth')) {
      setError('The baptism date cannot precede the date of birth.');
      return;
    }
    const body = {
      personId: personId || null,
      fullName,
      fullNameAm: value('fullNameAm') || null,
      gender: value('gender') || null,
      dateOfBirth: value('dateOfBirth') || null,
      phone: value('phone') || null,
      email: value('email') || null,
      nationalId: nationalId || null,
      christianName: value('christianName') || null,
      maritalStatus: value('maritalStatus') || 'Unknown',
      householdId: value('householdId') || null,
      memberNumber: memberNumber.trim() || null,
      joinedDate,
      status,
      endedDate: status === 'Active' ? null : endedDate || null,
      notes: value('notes') || null,
      confessorPersonId: confessor?.personId ?? null,
      educationLevel: value('educationLevel') || null,
      fieldOfStudy: value('fieldOfStudy') || null,
      occupation: value('occupation') || null,
      city: value('city') || null,
      subCity: value('subCity') || null,
      kebele: value('kebele') || null,
      secondaryPhone: value('secondaryPhone') || null,
      baptismDate: baptismDate || null,
      baptismLocation: value('baptismLocation') || null,
      baptismOfficiant: value('baptismOfficiant') || null,
    };
    setBusy(true);
    setError('');
    try {
      const result = await saveParishResult<RegisteredMember>('members', 'POST', body, accessToken);
      onSaved(`${result.fullName} registered with member number ${result.memberNumber}.`);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to register the member.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="new"
      size="form"
      title="Register parish member"
      description="Create the person record, parish membership and parish profile in one step."
      contextDescription="Registration reuses the shared person record, so the same person is never duplicated."
      navSections={['Person details', 'Parish membership', 'Parish profile', 'Baptism record']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)} noValidate>
        <div className="registry-form-section-heading registry-span-full" data-registry-section="0" tabIndex={-1}>
          <h3>Person details</h3>
          <p>The member is stored as one shared person record used by every EOTC ICAMIS module.</p>
        </div>

        {peopleAvailable && people.length > 0 ? (
          <label className="governance-field registry-span-full">
            <span>Existing person record (optional)</span>
            <select name="personId" value={personId} onChange={(event) => setPersonId(event.target.value)}>
              <option value="">Create a new person record</option>
              {people.map((person) => (
                <option key={person.id} value={person.id}>
                  {person.fullName}{person.phone ? ` · ${person.phone}` : ''}
                </option>
              ))}
            </select>
            <small className="registry-field-hint">
              Choose an existing person to add a new membership without duplicating their person record.
            </small>
          </label>
        ) : null}

        <label className="governance-field">
          <span>Full name (English){selectedPerson ? '' : ' *'}</span>
          <input
            key={`name-${personId}`}
            name="fullName"
            required={!selectedPerson}
            maxLength={400}
            defaultValue={selectedPerson?.fullName ?? ''}
            placeholder="e.g. Abebe Kebede Tadesse"
          />
        </label>
        <label className="governance-field">
          <span>Full name (አማርኛ)</span>
          <input
            key={`nameAm-${personId}`}
            name="fullNameAm"
            maxLength={400}
            defaultValue={selectedPerson?.fullNameAm ?? ''}
            placeholder="ሙሉ ስም በአማርኛ"
          />
        </label>
        <label className="governance-field">
          <span>Gender</span>
          <select name="gender" defaultValue="">
            <option value="">Not recorded</option>
            {GENDER_OPTIONS.map((option) => <option key={option} value={option}>{option}</option>)}
          </select>
        </label>
        <label className="governance-field">
          <span>Date of birth</span>
          <input name="dateOfBirth" type="date" />
        </label>
        <label className="governance-field">
          <span>Phone number</span>
          <input key={`phone-${personId}`} name="phone" type="tel" maxLength={50} defaultValue={selectedPerson?.phone ?? ''} placeholder="09…" />
        </label>
        <label className="governance-field">
          <span>Email address</span>
          <input key={`email-${personId}`} name="email" type="email" maxLength={256} defaultValue={selectedPerson?.email ?? ''} />
        </label>
        <label className="governance-field">
          <span>National ID / Fayda number{selectedPerson ? '' : ' *'}</span>
          <input
            key={`nationalId-${personId}`}
            name="nationalId"
            required={!selectedPerson}
            maxLength={50}
            placeholder="e.g. FIN / Fayda ID"
          />
          <small className="registry-field-hint">Unique per church to prevent duplicate registrations.</small>
        </label>

        <div className="registry-form-section-heading registry-span-full" data-registry-section="1" tabIndex={-1}>
          <h3>Parish membership</h3>
          <p>Record how this member is registered in the parish and link their household.</p>
        </div>

        <label className="governance-field">
          <span>Member number</span>
          <input
            name="memberNumber"
            maxLength={50}
            value={memberNumber}
            onChange={(event) => setMemberNumber(event.target.value)}
            placeholder="Leave blank to generate"
          />
          <small className="registry-field-hint">Automatic numbers use the open fiscal period’s document sequence.</small>
        </label>
        <label className="governance-field">
          <span>Status</span>
          <select name="status" value={status} onChange={(event) => setStatus(event.target.value as MembershipStatus)}>
            {STATUS_OPTIONS.map((option) => <option key={option} value={option}>{option}</option>)}
          </select>
        </label>
        <label className="governance-field">
          <span>Joined date *</span>
          <input name="joinedDate" type="date" value={joinedDate} onChange={(event) => setJoinedDate(event.target.value)} required />
        </label>
        {status !== 'Active' ? (
          <label className="governance-field">
            <span>Ended date *</span>
            <input name="endedDate" type="date" value={endedDate} min={joinedDate} onChange={(event) => setEndedDate(event.target.value)} required />
          </label>
        ) : null}
        <label className="governance-field">
          <span>Household</span>
          <select name="householdId" defaultValue={initialHouseholdId ?? ''}>
            <option value="">Not linked to a household</option>
            {households.filter((household) => household.isActive).map((household) => (
              <option key={household.id} value={household.id}>{household.householdNumber} — {household.name}</option>
            ))}
          </select>
        </label>
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={confessor}
            onChange={setConfessor}
            label="Confessor (ንስሐ አባት) — optional"
            placeholder="Search a member by name, member number or phone"
            hint="The confessor is stored as a reference to an existing person record."
          />
        </div>
        <label className="governance-field registry-span-full">
          <span>Membership notes</span>
          <textarea name="notes" className="registry-textarea" rows={2} maxLength={2000} placeholder="Optional administrative notes" />
        </label>

        <div className="registry-form-section-heading registry-span-full" data-registry-section="2" tabIndex={-1}>
          <h3>Parish profile</h3>
          <p>Parish-specific details: Christian name, marital status, work and address.</p>
        </div>

        <label className="governance-field">
          <span>Christian name (ስመ ክርስትና)</span>
          <input name="christianName" maxLength={200} placeholder="e.g. Wolde Giorgis" />
        </label>
        <label className="governance-field">
          <span>Marital status (የጋብቻ ሁኔታ)</span>
          <select name="maritalStatus" defaultValue="Unknown">
            {MARITAL_OPTIONS.map((option) => <option key={option} value={option}>{option}</option>)}
          </select>
        </label>
        <label className="governance-field">
          <span>Education level (የት/ት ደረጃ)</span>
          <input name="educationLevel" maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Field of study (የተመረቁበት ሙያ)</span>
          <input name="fieldOfStudy" maxLength={200} />
        </label>
        <label className="governance-field">
          <span>Occupation (ሥራ)</span>
          <input name="occupation" maxLength={200} />
        </label>
        <label className="governance-field">
          <span>Secondary phone (አማራጭ-2)</span>
          <input name="secondaryPhone" type="tel" maxLength={50} />
        </label>
        <label className="governance-field">
          <span>City (ከተማ)</span>
          <input name="city" maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Sub-city (ክ/ከተማ)</span>
          <input name="subCity" maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Kebele (ቀበሌ)</span>
          <input name="kebele" maxLength={100} />
        </label>

        <div className="registry-form-section-heading registry-span-full" data-registry-section="3" tabIndex={-1}>
          <h3>Baptism record (optional)</h3>
          <p>When a baptism date is given, a baptism entry is added to the sacrament register together with this registration.</p>
        </div>

        <label className="governance-field">
          <span>Baptism date</span>
          <input name="baptismDate" type="date" />
        </label>
        <label className="governance-field">
          <span>Church or location</span>
          <input name="baptismLocation" maxLength={300} placeholder="Where the baptism took place" />
        </label>
        <label className="governance-field">
          <span>Officiating clergy</span>
          <input name="baptismOfficiant" maxLength={200} placeholder="e.g. Father Tesfaye" />
        </label>

        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Registering…' : 'Register member'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}
