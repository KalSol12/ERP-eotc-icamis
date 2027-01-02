import { useState, type FormEvent } from 'react';
import { saveParishData } from '../../api';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import { MARITAL_OPTIONS, statusLabel } from './helpers';
import { MemberPicker, type PickedPerson } from './MemberPicker';
import type { ConfessorSummary, MemberProfile, PersonDetail } from './types';

export function EditPersonDialog({ accessToken, membershipId, person, onClose, onSaved }: {
  accessToken: string;
  membershipId: string;
  person: PersonDetail;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    if (!value('fullName')) {
      setError('Enter the full name.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      await saveParishData(`members/${membershipId}/person`, 'PUT', {
        fullName: value('fullName'),
        fullNameAm: value('fullNameAm') || null,
        gender: value('gender') || null,
        dateOfBirth: value('dateOfBirth') || null,
        phone: value('phone') || null,
        email: value('email') || null,
        nationalId: value('nationalId'),
      }, accessToken);
      onSaved('Personal information updated.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to update personal information.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="medium"
      title="Edit personal information"
      description={`Update the identity record of ${person.fullName}.`}
      contextDescription="These details come from the shared person record used across EOTC ICAMIS modules."
      navSections={['Personal information']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field">
          <span>Full name (English)</span>
          <input name="fullName" defaultValue={person.fullName} maxLength={400} required />
        </label>
        <label className="governance-field">
          <span>Full name (አማርኛ)</span>
          <input name="fullNameAm" defaultValue={person.fullNameAm ?? ''} maxLength={400} placeholder="ሙሉ ስም በአማርኛ" />
        </label>
        <label className="governance-field">
          <span>Gender</span>
          <select name="gender" defaultValue={person.gender ?? ''}>
            <option value="">Not recorded</option>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
          </select>
        </label>
        <label className="governance-field">
          <span>Date of birth</span>
          <input name="dateOfBirth" type="date" defaultValue={person.dateOfBirth ?? ''} />
        </label>
        <label className="governance-field">
          <span>Phone number</span>
          <input name="phone" type="tel" defaultValue={person.phone ?? ''} maxLength={50} />
        </label>
        <label className="governance-field">
          <span>Email address</span>
          <input name="email" type="email" defaultValue={person.email ?? ''} maxLength={256} />
        </label>
        <label className="governance-field">
          <span>National ID / Fayda number</span>
          <input name="nationalId" defaultValue={person.nationalId ?? ''} maxLength={50} placeholder="e.g. FIN / Fayda ID" />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'Save changes'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

export function EditParishProfileDialog({ accessToken, profile, memberName, onClose, onSaved }: {
  accessToken: string;
  profile: MemberProfile;
  memberName?: string;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    const legacyFamilySizeText = value('legacyFamilySize');
    setBusy(true);
    setError('');
    try {
      await saveParishData(`members/${profile.personId}/profile`, 'PUT', {
        christianName: value('christianName') || null,
        maritalStatus: value('maritalStatus') || 'Unknown',
        // The profile endpoint replaces the confessor fields, so the current values are sent back unchanged.
        confessorPersonId: profile.confessorPersonId,
        confessorName: profile.confessorName,
        educationLevel: value('educationLevel') || null,
        fieldOfStudy: value('fieldOfStudy') || null,
        occupation: value('occupation') || null,
        city: value('city') || null,
        subCity: value('subCity') || null,
        kebele: value('kebele') || null,
        secondaryPhone: value('secondaryPhone') || null,
        legacyFamilySize: legacyFamilySizeText === '' ? null : Number(legacyFamilySizeText),
      }, accessToken);
      onSaved('Parish profile updated.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to update the parish profile.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="medium"
      title="Edit parish profile"
      description={memberName ? `Parish details for ${memberName}.` : 'Parish details for this member.'}
      contextDescription="Christian name, marital status, education, occupation and address held by the parish registry."
      navSections={['Parish profile']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)}>
        <label className="governance-field">
          <span>Christian name (ስመ ክርስትና)</span>
          <input name="christianName" defaultValue={profile.christianName ?? ''} maxLength={200} />
        </label>
        <label className="governance-field">
          <span>Marital status (የጋብቻ ሁኔታ)</span>
          <select name="maritalStatus" defaultValue={statusLabel(profile.maritalStatus) === '—' ? 'Unknown' : String(profile.maritalStatus)}>
            {MARITAL_OPTIONS.map((option) => <option key={option} value={option}>{option}</option>)}
          </select>
        </label>
        <label className="governance-field">
          <span>Education level (የት/ት ደረጃ)</span>
          <input name="educationLevel" defaultValue={profile.educationLevel ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Field of study (የተመረቁበት ሙያ)</span>
          <input name="fieldOfStudy" defaultValue={profile.fieldOfStudy ?? ''} maxLength={200} />
        </label>
        <label className="governance-field">
          <span>Occupation (ሥራ)</span>
          <input name="occupation" defaultValue={profile.occupation ?? ''} maxLength={200} />
        </label>
        <label className="governance-field">
          <span>Secondary phone (አማራጭ-2)</span>
          <input name="secondaryPhone" type="tel" defaultValue={profile.secondaryPhone ?? ''} maxLength={50} />
        </label>
        <label className="governance-field">
          <span>City (ከተማ)</span>
          <input name="city" defaultValue={profile.city ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Sub-city (ክ/ከተማ)</span>
          <input name="subCity" defaultValue={profile.subCity ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Kebele (ቀበሌ)</span>
          <input name="kebele" defaultValue={profile.kebele ?? ''} maxLength={100} />
        </label>
        <label className="governance-field">
          <span>Legacy family size (Excel snapshot)</span>
          <input name="legacyFamilySize" type="number" min={0} defaultValue={profile.legacyFamilySize ?? ''} />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'Save parish profile'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

export function AssignConfessorDialog({ accessToken, membershipId, memberName, memberPersonId, current, onClose, onSaved }: {
  accessToken: string;
  membershipId: string;
  memberName: string;
  memberPersonId: string;
  current: ConfessorSummary | null;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [picked, setPicked] = useState<PickedPerson | null>(null);
  const [name, setName] = useState('');

  async function save(confessorPersonId: string | null, confessorName: string | null, notice: string) {
    setBusy(true);
    setError('');
    try {
      await saveParishData(`members/${membershipId}/confessor`, 'PUT', { confessorPersonId, confessorName }, accessToken);
      onSaved(notice);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to update the confessor.');
    } finally {
      setBusy(false);
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    if (picked) {
      void save(picked.personId, null, 'Confessor assigned. The previous assignment is kept in the activity history.');
      return;
    }
    const trimmed = name.trim();
    if (!trimmed) {
      setError('Choose a member or enter the confessor’s name.');
      return;
    }
    void save(null, trimmed, 'Confessor recorded. The previous assignment is kept in the activity history.');
  }

  return (
    <RegistryFloatingForm
      section="Members"
      mode="edit"
      size="compact"
      title={current ? 'Change confessor (ንስሐ አባት)' : 'Assign confessor (ንስሐ አባት)'}
      description={`Record the confessor of ${memberName}.`}
      contextDescription="A confessor is an existing person record; no separate duplicate person is created."
      navSections={['Confessor']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={submit}>
        {current ? (
          <div className="registry-span-full pp-info-strip">
            <span>Current confessor</span>
            <strong>{current.name}{current.phone ? ` · ${current.phone}` : ''}</strong>
          </div>
        ) : null}
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={picked}
            onChange={setPicked}
            label="Confessor (search registered members)"
            placeholder="Search a member by name, member number or phone"
            excludePersonId={memberPersonId}
            hint="Pick an existing person record. If the confessor is not in the member directory, enter their name below."
          />
        </div>
        {!picked ? (
          <label className="governance-field registry-span-full">
            <span>Or enter the confessor’s name</span>
            <input
              name="confessorName"
              value={name}
              onChange={(event) => setName(event.target.value)}
              maxLength={200}
              placeholder="e.g. Melake Genet Gebre Mariam"
            />
          </label>
        ) : null}
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : 'Save confessor'}</button>
          {current ? (
            <button
              className="governance-action is-destructive"
              type="button"
              disabled={busy}
              onClick={() => void save(null, null, 'Confessor removed. The previous assignment is kept in the activity history.')}
            >
              Remove confessor
            </button>
          ) : null}
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}
