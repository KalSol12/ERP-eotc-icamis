import { useEffect, useState, type FormEvent } from 'react';
import {
  getOrganizationData,
  getParishData,
  getPeople,
  saveParishData,
  type DualDateDto,
  type DualDateInput,
} from '../api';
import { RegistryFloatingForm } from './ui/RegistryFloatingForm';
import { ParishRegistryImportPanel } from './ParishRegistryImportPanel';

type Props = { accessToken: string; permissions: string[] };
type Row = { id: string; [key: string]: unknown };
type Section = 'memberships' | 'households' | 'sacraments' | 'imports';
type Mode = 'new' | 'edit' | 'status' | 'unit' | 'householdMember' | 'history' | 'householdList' | 'profile' | 'sacramentDetail';

const STATUS_LABELS = ['Active', 'Inactive', 'Transferred', 'Deceased'];
const RELATIONSHIP_LABELS = ['Head', 'Spouse', 'Child', 'Parent', 'Other'];
const MARITAL_LABELS = ['Unknown', 'Single', 'Married', 'Widowed', 'Divorced', 'Monastic'];
const SACRAMENT_OPTIONS = [
  { value: 'Baptism', label: 'Infant Baptism (የልደት/ክርስትና)' },
  { value: 'Marriage', label: 'Marriage (የጋብቻ)' },
  { value: 'Funeral', label: 'Death & Burial (የሙታን)' },
  { value: 'AdultConvertBaptism', label: 'Convert Baptism (የአዳዲስ ተጠማቂያን)' },
  { value: 'CatechumenEntry', label: 'Catechumen Entry' },
];

const sections: { id: Section; label: string; page: string; columns: { key: string; label: string }[] }[] = [
  {
    id: 'memberships',
    label: 'Members',
    page: 'registry.memberships',
    columns: [
      { key: 'memberNumber', label: 'Member #' },
      { key: 'personId', label: 'Person' },
      { key: 'status', label: 'Status' },
      { key: 'joinedDate', label: 'Joined' },
      { key: 'endedDate', label: 'Ended' },
    ],
  },
  {
    id: 'households',
    label: 'Households',
    page: 'registry.households',
    columns: [
      { key: 'householdNumber', label: 'Household #' },
      { key: 'name', label: 'Name' },
      { key: 'locationSummary', label: 'City / Sub-city / Kebele' },
      { key: 'phone', label: 'Phone' },
      { key: 'memberCount', label: 'Members' },
    ],
  },
  {
    id: 'sacraments',
    label: 'Sacrament register',
    page: 'registry.sacraments',
    columns: [
      { key: 'entryNumber', label: 'Entry #' },
      { key: 'type', label: 'Type' },
      { key: 'personId', label: 'Person' },
      { key: 'christianName', label: 'Christian name' },
      { key: 'eventDate', label: 'Event date' },
      { key: 'confessorName', label: 'Confessor' },
    ],
  },
  {
    id: 'imports',
    label: 'Import',
    page: 'registry.memberships',
    columns: [],
  },
];

const registryNavigation = {
  memberships: { description: 'Parish membership records', icon: <><circle cx="9" cy="8" r="3"/><path d="M3 20v-2a6 6 0 0 1 12 0v2M16 5a3 3 0 0 1 0 6m2 3a5 5 0 0 1 3 5"/></> },
  households: { description: 'Families and households', icon: <><path d="m3 10 9-7 9 7v10H5V10M9 20v-7h6v7"/></> },
  sacraments: { description: 'Sacrament entries', icon: <><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15"/></> },
  imports: { description: 'Upload registry records', icon: <><path d="M12 16V3m-5 5 5-5 5 5M4 15v5h16v-5"/></> },
};

function enumLabel(value: unknown, labels: string[]): string {
  if (typeof value === 'string') return value;
  if (typeof value === 'number') return labels[value] ?? String(value);
  return '—';
}

function sacramentLabel(value: unknown): string {
  if (typeof value === 'number') return SACRAMENT_OPTIONS[value]?.label ?? String(value);
  const match = SACRAMENT_OPTIONS.find((opt) => opt.value === value);
  return match?.label ?? String(value ?? '—');
}

function formatDualDate(gregorian: unknown, dual: unknown): string {
  if (!gregorian) return '—';
  const d = dual as DualDateDto | null | undefined;
  const eth = d?.ethiopian?.formattedAm;
  return eth ? `${String(gregorian)} (${eth})` : String(gregorian);
}

function readDualInput(data: FormData, prefix: string): DualDateInput | null {
  const gregorian = String(data.get(prefix) ?? '').trim();
  const ethYear = String(data.get(`${prefix}_ethYear`) ?? '').trim();
  const ethMonth = String(data.get(`${prefix}_ethMonth`) ?? '').trim();
  const ethDay = String(data.get(`${prefix}_ethDay`) ?? '').trim();

  if (ethYear && ethMonth && ethDay) {
    return {
      gregorian: gregorian || null,
      ethiopian: { year: Number(ethYear), month: Number(ethMonth), day: Number(ethDay) },
    };
  }
  if (gregorian) {
    return { gregorian, ethiopian: null };
  }
  return null;
}

function strOrNull(value: FormDataEntryValue | null): string | null {
  const s = String(value ?? '').trim();
  return s === '' ? null : s;
}

function intOrNull(value: FormDataEntryValue | null): number | null {
  const s = String(value ?? '').trim();
  if (s === '') return null;
  const n = Number(s);
  return Number.isNaN(n) ? null : n;
}

type DualDateFieldProps = { name: string; label: string; defaultValue?: string; required?: boolean; gregorianOnly?: boolean };

function DualDateField({ name, label, defaultValue = '', required = false, gregorianOnly = false }: DualDateFieldProps) {
  return (
    <div className={'registry-dual-date registry-span-full' + (gregorianOnly ? ' registry-single-date' : '')}>
      <label className="governance-field">
        <span className="registry-date-label">{label}{gregorianOnly ? '' : ' (Gregorian)'}{name === 'endedDate' && <small className="registry-required-badge">Required if inactive</small>}</span>
        <input name={name} type="date" defaultValue={defaultValue} required={gregorianOnly && required} />
      </label>
      {!gregorianOnly && <>
      <label className="governance-field">
        <span>E.C. Year (ዓ.ም)</span>
        <input name={`${name}_ethYear`} type="number" min={1900} max={2200} placeholder="2018" />
      </label>
      <label className="governance-field">
        <span>E.C. Month (1–13)</span>
        <input name={`${name}_ethMonth`} type="number" min={1} max={13} placeholder="1" />
      </label>
      <label className="governance-field">
        <span>E.C. Day (1–30)</span>
        <input name={`${name}_ethDay`} type="number" min={1} max={30} placeholder="1" />
      </label>
      </>}
      {required && !gregorianOnly && <span className="registry-hint">Enter either Gregorian or Ethiopian date.</span>}
    </div>
  );
}

export function ParishRegistryWorkspace({ accessToken, permissions }: Props) {
  const canImportAny =
    permissions.includes('registry.memberships:Import') || permissions.includes('registry.sacraments:Import');
  const visible = sections.filter((s) =>
    s.id === 'imports' ? canImportAny : permissions.includes(`${s.page}:View`),
  );

  const [section, setSection] = useState<Section>('memberships');
  const selected = visible.find((s) => s.id === section) ?? visible[0];
  const [rows, setRows] = useState<Row[]>([]);
  const [people, setPeople] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [households, setHouseholds] = useState<Row[]>([]);
  const [mode, setMode] = useState<Mode | null>(null);
  const [item, setItem] = useState<Row | null>(null);
  const [profile, setProfile] = useState<Record<string, unknown> | null>(null);
  const [history, setHistory] = useState<Row[]>([]);
  const [sacramentType, setSacramentType] = useState('Baptism');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const sectionId = selected?.id;

  useEffect(() => {
    if (!sectionId || sectionId === 'imports') return;
    let active = true;
    setError('');
    void getParishData<Row[]>(sectionId, accessToken)
      .then((data) => { if (active) setRows(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    void getPeople(accessToken).then((data) => { if (active) setPeople(data); }).catch(() => {});
    void getOrganizationData<Row[]>('units', accessToken).then((data) => { if (active) setUnits(data); }).catch(() => {});
    void getParishData<Row[]>('households', accessToken).then((data) => { if (active) setHouseholds(data); }).catch(() => {});
    return () => { active = false; };
  }, [sectionId, accessToken, revision]);

  function open(next: Mode, row: Row | null = null) {
    setMode(next);
    setItem(row);
    setError('');
    setNotice('');
    setHistory([]);
    setProfile(null);
    if (next === 'new' && sectionId === 'sacraments') {
      setSacramentType(row?.type ? String(row.type) : 'Baptism');
    }
    if (next === 'history' && row) {
      void Promise.all([
        getParishData<Row[]>(`memberships/${row.id}/history`, accessToken),
        getParishData<Row[]>(`memberships/${row.id}/units`, accessToken),
      ])
        .then(([statuses, terms]) =>
          setHistory([...statuses.map((x) => ({ ...x, kind: 'Status' })), ...terms.map((x) => ({ ...x, kind: 'Unit' }))]),
        )
        .catch((e: Error) => setError(e.message));
    }
    if (next === 'householdList' && row) {
      void getParishData<Row[]>(`households/${row.id}/members`, accessToken)
        .then(setHistory)
        .catch((e: Error) => setError(e.message));
    }
    if (next === 'profile' && row) {
      const personId = String(row.personId);
      void getParishData<Record<string, unknown>>(`members/${personId}/profile`, accessToken)
        .then(setProfile)
        .catch(() => setProfile({}));
    }
  }

  function personName(id: unknown): string {
    if (!id) return '—';
    return (people.find((p) => p.id === id)?.fullName as string) ?? String(id);
  }

  function unitName(id: unknown): string {
    if (!id) return '—';
    return (units.find((u) => u.id === id)?.name as string) ?? String(id);
  }

  async function submitMembership(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    if (mode === 'edit' && item) {
      await runSave(`memberships/${item.id}`, 'PUT', {
        memberNumber: String(data.get('memberNumber') ?? '').trim(),
        householdId: strOrNull(data.get('householdId')),
        notes: strOrNull(data.get('notes')),
      });
      return;
    }
    const joinedInput = readDualInput(data, 'joinedDate');
    const endedInput = readDualInput(data, 'endedDate');
    if (!joinedInput) {
      setError('Enter either a Gregorian or Ethiopian joined date.');
      return;
    }
    await runSave('memberships', 'POST', {
      memberNumber: strOrNull(data.get('memberNumber')),
      personId: String(data.get('personId') ?? ''),
      householdId: strOrNull(data.get('householdId')),
      status: String(data.get('status') ?? 'Active'),
      joinedDate: joinedInput.gregorian ?? '0001-01-01',
      joinedDateInput: joinedInput,
      endedDate: endedInput?.gregorian ?? null,
      endedDateInput: endedInput,
      notes: strOrNull(data.get('notes')),
    });
  }

  async function submitProfile(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!item) return;
    const data = new FormData(event.currentTarget);
    await runSave(`members/${String(item.personId)}/profile`, 'PUT', {
      christianName: strOrNull(data.get('christianName')),
      maritalStatus: String(data.get('maritalStatus') ?? 'Unknown'),
      confessorPersonId: strOrNull(data.get('confessorPersonId')),
      confessorName: strOrNull(data.get('confessorName')),
      educationLevel: strOrNull(data.get('educationLevel')),
      fieldOfStudy: strOrNull(data.get('fieldOfStudy')),
      occupation: strOrNull(data.get('occupation')),
      city: strOrNull(data.get('city')),
      subCity: strOrNull(data.get('subCity')),
      kebele: strOrNull(data.get('kebele')),
      secondaryPhone: strOrNull(data.get('secondaryPhone')),
      legacyFamilySize: intOrNull(data.get('legacyFamilySize')),
    });
  }

  async function submitHousehold(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const body = {
      householdNumber: strOrNull(data.get('householdNumber')),
      name: String(data.get('name') ?? '').trim(),
      headOfHouseholdPersonId: strOrNull(data.get('headOfHouseholdPersonId')),
      address: strOrNull(data.get('address')),
      city: strOrNull(data.get('city')),
      subCity: strOrNull(data.get('subCity')),
      kebele: strOrNull(data.get('kebele')),
      phone: strOrNull(data.get('phone')),
    };
    if (mode === 'edit' && item) {
      await runSave(`households/${item.id}`, 'PUT', body);
    } else {
      await runSave('households', 'POST', body);
    }
  }

  async function submitSacrament(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const eventDateInput = readDualInput(data, 'eventDate');
    if (!eventDateInput) {
      setError('Enter either a Gregorian or Ethiopian event date.');
      return;
    }

    const type = String(data.get('type') ?? 'Baptism');
    const body: Record<string, unknown> = {
      entryNumber: strOrNull(data.get('entryNumber')),
      type,
      personId: String(data.get('personId') ?? ''),
      relatedPersonId: strOrNull(data.get('relatedPersonId')),
      householdId: strOrNull(data.get('householdId')),
      eventDate: eventDateInput.gregorian ?? '0001-01-01',
      eventDateInput,
      location: strOrNull(data.get('location')),
      officiant: strOrNull(data.get('officiant')),
      christianName: strOrNull(data.get('christianName')),
      confessorPersonId: strOrNull(data.get('confessorPersonId')),
      confessorName: strOrNull(data.get('confessorName')),
      contactPhone: strOrNull(data.get('contactPhone')),
      legacySerialNumber: strOrNull(data.get('legacySerialNumber')),
      correctsEntryId: strOrNull(data.get('correctsEntryId')),
      correctionReason: strOrNull(data.get('correctionReason')),
      notes: strOrNull(data.get('notes')),
    };

    if (type === 'Baptism') {
      const birthInput = readDualInput(data, 'birthDate');
      body.baptismDetail = {
        birthDate: birthInput?.gregorian ?? null,
        birthDateInput: birthInput,
        motherPersonId: strOrNull(data.get('motherPersonId')),
        motherName: strOrNull(data.get('motherName')),
        birthCertificateNumber: strOrNull(data.get('birthCertificateNumber')),
      };
    } else if (type === 'AdultConvertBaptism') {
      body.convertBaptismDetail = {
        ageAtBaptism: intOrNull(data.get('ageAtBaptism')),
        previousDenomination: strOrNull(data.get('previousDenomination')),
        city: strOrNull(data.get('detailCity')),
        subCity: strOrNull(data.get('detailSubCity')),
        kebele: strOrNull(data.get('detailKebele')),
      };
    } else if (type === 'Marriage') {
      body.marriageDetail = {
        groomChristianName: strOrNull(data.get('groomChristianName')),
        brideChristianName: strOrNull(data.get('brideChristianName')),
        marriageCertificateNumber: strOrNull(data.get('marriageCertificateNumber')),
      };
    } else if (type === 'Funeral') {
      const deathInput = readDualInput(data, 'deathDate');
      const burialInput = readDualInput(data, 'burialDate');
      body.deathBurialDetail = {
        ageAtDeath: intOrNull(data.get('ageAtDeath')),
        deathDate: deathInput?.gregorian ?? null,
        deathDateInput: deathInput,
        burialDate: burialInput?.gregorian ?? null,
        burialDateInput: burialInput,
        causeOfDeath: strOrNull(data.get('causeOfDeath')),
        nextOfKinName: strOrNull(data.get('nextOfKinName')),
        nextOfKinRelationship: strOrNull(data.get('nextOfKinRelationship')),
        nextOfKinPhone: strOrNull(data.get('nextOfKinPhone')),
      };
    }

    await runSave('sacraments', 'POST', body);
  }

  async function submitSimpleAction(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!item) return;
    const data = new FormData(event.currentTarget);
    if (mode === 'status') {
      const effectiveInput = readDualInput(data, 'effectiveDate');
      if (!effectiveInput) {
        setError('Enter either a Gregorian or Ethiopian effective date.');
        return;
      }
      await runSave(`memberships/${item.id}/status`, 'PUT', {
        status: String(data.get('status') ?? 'Active'),
        effectiveDate: effectiveInput.gregorian ?? '0001-01-01',
        effectiveDateInput: effectiveInput,
      });
    } else if (mode === 'unit') {
      await runSave(`memberships/${item.id}/units`, 'POST', {
        organizationUnitId: String(data.get('organizationUnitId') ?? ''),
        startDate: String(data.get('startDate') ?? ''),
      });
    } else if (mode === 'householdMember') {
      await runSave(`households/${item.id}/members`, 'POST', {
        personId: String(data.get('personId') ?? ''),
        relationship: String(data.get('relationship') ?? 'Other'),
      });
    }
  }

  async function runSave(path: string, method: 'POST' | 'PUT', body: object) {
    setBusy(true);
    setError('');
    try {
      await saveParishData(path, method, body, accessToken);
      setMode(null);
      setItem(null);
      setNotice('Changes saved.');
      setRevision((n) => n + 1);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to save.');
    } finally {
      setBusy(false);
    }
  }

  async function endTerm(term: Row) {
    if (!item) return;
    const date = window.prompt('End date (YYYY-MM-DD)');
    if (!date) return;
    setBusy(true);
    setError('');
    try {
      await saveParishData(`memberships/${item.id}/units/${term.id}/end`, 'PUT', { endDate: date }, accessToken);
      open('history', item);
      setNotice('Association ended.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to end association.');
    } finally {
      setBusy(false);
    }
  }

  function displayCell(key: string, row: Row): string {
    if (key === 'personId') return personName(row.personId);
    if (key === 'status') return enumLabel(row.status, STATUS_LABELS);
    if (key === 'type') return sacramentLabel(row.type);
    if (key === 'joinedDate') return formatDualDate(row.joinedDate, row.joinedDateDual);
    if (key === 'endedDate') return formatDualDate(row.endedDate, row.endedDateDual);
    if (key === 'eventDate') return formatDualDate(row.eventDate, row.eventDateDual);
    if (key === 'locationSummary') {
      const parts = [row.city, row.subCity, row.kebele].filter(Boolean).map(String);
      return parts.length ? parts.join(' / ') : String(row.address ?? '—');
    }
    const val = row[key];
    return val === null || val === undefined || val === '' ? '—' : String(val);
  }

  if (!selected) return <p>No Parish Registry pages are available.</p>;
  const canCreate = selected.id !== 'imports' && permissions.includes(`${selected.page}:Create`);
  const canEdit = selected.id !== 'imports' && permissions.includes(`${selected.page}:Edit`);

  return (
    <div className="governance-workspace parish-registry-workspace">
      <div className="governance-heading registry-header-card">
        <div className="registry-header-title">
          <span className="registry-header-icon" aria-hidden="true">
            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15" /></svg>
          </span>
          <div><p className="workspace-eyebrow">Parish Registry</p><h2>{selected.label}</h2></div>
        </div>
        {canCreate && <button className="governance-primary registry-add-button" type="button" onClick={() => open('new')}>
          <span aria-hidden="true">＋</span> Add record
        </button>}
      </div>

      <nav className="governance-tabs registry-section-nav" aria-label="Parish Registry sections">
        {visible.map((s) => (
          <button
            key={s.id}
            aria-current={s.id === selected.id ? 'page' : undefined}
            className={s.id === selected.id ? 'governance-tab is-active' : 'governance-tab'}
            onClick={() => {
              setSection(s.id);
              setMode(null);
              setItem(null);
              setNotice('');
              setError('');
            }}
          >
            <span className="registry-section-icon" aria-hidden="true">
              <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">{registryNavigation[s.id].icon}</svg>
            </span>
            <span className="registry-section-text"><strong>{s.label}</strong><small>{registryNavigation[s.id].description}</small></span>
          </button>
        ))}
      </nav>

      {error && mode !== 'new' && mode !== 'edit' && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}

      {selected.id === 'imports' ? (
        <ParishRegistryImportPanel
          accessToken={accessToken}
          permissions={permissions}
          onCommitted={() => setRevision((n) => n + 1)}
        />
      ) : (
        <>
          {sectionId === 'memberships' && (mode === 'new' || mode === 'edit') && (
            <RegistryFloatingForm section={selected.label} mode={mode === 'edit' ? 'edit' : 'new'} busy={busy} error={error} onClose={() => setMode(null)}>
              <form key={`mem-${mode}-${item?.id ?? 'new'}`} className="governance-form" onSubmit={(e) => void submitMembership(e)}>
              <div className="registry-form-section-heading" data-registry-section="0" tabIndex={-1}>
                <h3>Member details</h3><p>Choose who the record belongs to and how it should appear in the registry.</p>
              </div>
              <div className="registry-membership-fields registry-span-full">
              {mode === 'new' && (
                  <label className="governance-field">
                    <span>Person</span>
                    <select name="personId" required defaultValue="">
                      <option value="">Select person</option>
                      {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                    </select>
                  </label>
              )}
              <label className="governance-field">
                <span>Member number</span>
                <input name="memberNumber" placeholder="Enter a member number" defaultValue={String(item?.memberNumber ?? '')} required={mode === 'edit'} />
                {mode === 'new' && <small className="registry-field-hint">Leave blank to generate a number automatically.</small>}
              </label>
              <label className="governance-field">
                <span>Household</span>
                <select name="householdId" defaultValue={String(item?.householdId ?? '')}>
                  <option value="">None</option>
                  {households.map((h) => <option key={h.id} value={h.id}>{String(h.householdNumber)} — {String(h.name)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Status</span>
                <select name="status" defaultValue={String(item?.status ?? 'Active')}>
                  {STATUS_LABELS.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
              </label>
              </div>
              {mode === 'new' && (
                <>
                  <div className="registry-membership-dates registry-span-full">
                    <div className="registry-date-heading" data-registry-section="1" tabIndex={-1}><strong>Membership dates</strong><p>Record when the membership began or ended.</p></div>
                    <DualDateField name="joinedDate" label="Joined date" required gregorianOnly />
                    <DualDateField name="endedDate" label="Ended date" gregorianOnly />
                  </div>
                </>
              )}
              <label className="governance-field registry-span-full" data-registry-section="2" tabIndex={-1}>
                <span>Notes</span>
                <textarea className="registry-textarea" name="notes" placeholder="Add relevant membership notes" defaultValue={String(item?.notes ?? '')} />
              </label>
              <div className="registry-actions-row registry-span-full">
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
                <button className="governance-primary" disabled={busy}>{mode === 'new' ? 'Save member' : 'Save changes'}</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {mode === 'profile' && item && profile && (
            <form key={`profile-${item.id}`} className="governance-form" onSubmit={(e) => void submitProfile(e)}>
              <h3>Parish member profile (የምዕመናን መመዝገብ) — {personName(item.personId)}</h3>
              <label className="governance-field">
                <span>Christian name (ስመ ክርስትና)</span>
                <input name="christianName" defaultValue={String(profile.christianName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Marital status (የጋብቻ ሁኔታ)</span>
                <select name="maritalStatus" defaultValue={enumLabel(profile.maritalStatus ?? 'Unknown', MARITAL_LABELS)}>
                  {MARITAL_LABELS.map((m) => <option key={m} value={m}>{m}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Confessor (linked person)</span>
                <select name="confessorPersonId" defaultValue={String(profile.confessorPersonId ?? '')}>
                  <option value="">None</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Confessor name (የንስሐ አባት)</span>
                <input name="confessorName" defaultValue={String(profile.confessorName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Education level (የት/ት ደረጃ)</span>
                <input name="educationLevel" defaultValue={String(profile.educationLevel ?? '')} />
              </label>
              <label className="governance-field">
                <span>Field of study (የተመረቁበት ሙያ)</span>
                <input name="fieldOfStudy" defaultValue={String(profile.fieldOfStudy ?? '')} />
              </label>
              <label className="governance-field">
                <span>Occupation (ሥራ)</span>
                <input name="occupation" defaultValue={String(profile.occupation ?? '')} />
              </label>
              <label className="governance-field">
                <span>City (ከተማ)</span>
                <input name="city" defaultValue={String(profile.city ?? '')} />
              </label>
              <label className="governance-field">
                <span>Sub-city (ክ/ከተማ)</span>
                <input name="subCity" defaultValue={String(profile.subCity ?? '')} />
              </label>
              <label className="governance-field">
                <span>Kebele (ቀበሌ)</span>
                <input name="kebele" defaultValue={String(profile.kebele ?? '')} />
              </label>
              <label className="governance-field">
                <span>Secondary phone (አማራጭ-2)</span>
                <input name="secondaryPhone" defaultValue={String(profile.secondaryPhone ?? '')} />
              </label>
              <label className="governance-field">
                <span>Legacy family size (Excel snapshot)</span>
                <input name="legacyFamilySize" type="number" min={0} defaultValue={String(profile.legacyFamilySize ?? '')} />
              </label>
              <div className="registry-actions-row registry-span-full">
                {canEdit && <button className="governance-primary" disabled={busy}>Save profile</button>}
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Close</button>
              </div>
            </form>
          )}

          {sectionId === 'households' && (mode === 'new' || mode === 'edit') && (
            <RegistryFloatingForm section={selected.label} mode={mode === 'edit' ? 'edit' : 'new'} busy={busy} error={error} onClose={() => setMode(null)}>
              <form key={`hh-${mode}-${item?.id ?? 'new'}`} className="governance-form" onSubmit={(e) => void submitHousehold(e)}>
              <h3>{mode === 'new' ? 'Add household' : 'Edit household'}</h3>
              <label className="governance-field">
                <span>Household number {mode === 'new' ? '(blank = auto)' : ''}</span>
                <input name="householdNumber" defaultValue={String(item?.householdNumber ?? '')} required={mode === 'edit'} />
              </label>
              <label className="governance-field">
                <span>Name</span>
                <input name="name" defaultValue={String(item?.name ?? '')} required />
              </label>
              <label className="governance-field">
                <span>Head of household</span>
                <select name="headOfHouseholdPersonId" defaultValue={String(item?.headOfHouseholdPersonId ?? '')}>
                  <option value="">None</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Address</span>
                <input name="address" defaultValue={String(item?.address ?? '')} />
              </label>
              <label className="governance-field">
                <span>City (ከተማ)</span>
                <input name="city" defaultValue={String(item?.city ?? '')} />
              </label>
              <label className="governance-field">
                <span>Sub-city (ክ/ከተማ)</span>
                <input name="subCity" defaultValue={String(item?.subCity ?? '')} />
              </label>
              <label className="governance-field">
                <span>Kebele (ቀበሌ)</span>
                <input name="kebele" defaultValue={String(item?.kebele ?? '')} />
              </label>
              <label className="governance-field">
                <span>Phone</span>
                <input name="phone" defaultValue={String(item?.phone ?? '')} />
              </label>
              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {sectionId === 'sacraments' && mode === 'new' && (
            <RegistryFloatingForm section={selected.label} mode="new" busy={busy} error={error} onClose={() => setMode(null)}>
              <form key={`sac-${item?.id ?? 'new'}`} className="governance-form" onSubmit={(e) => void submitSacrament(e)}>
              <h3>{item?.correctsEntryId ? `Correction for ${String(item.entryNumber ?? item.correctsEntryId)}` : 'Add sacrament register entry'}</h3>
              <label className="governance-field">
                <span>Entry number (blank = auto)</span>
                <input name="entryNumber" />
              </label>
              <label className="governance-field">
                <span>Register type</span>
                <select name="type" value={sacramentType} onChange={(e) => setSacramentType(e.target.value)}>
                  {SACRAMENT_OPTIONS.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Person</span>
                <select name="personId" required defaultValue={String(item?.personId ?? '')}>
                  <option value="">Select person</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Related person (e.g. bride)</span>
                <select name="relatedPersonId" defaultValue={String(item?.relatedPersonId ?? '')}>
                  <option value="">None</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Household</span>
                <select name="householdId" defaultValue={String(item?.householdId ?? '')}>
                  <option value="">None</option>
                  {households.map((h) => <option key={h.id} value={h.id}>{String(h.householdNumber)} — {String(h.name)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Christian name (ስመ ክርስትና)</span>
                <input name="christianName" defaultValue={String(item?.christianName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Confessor (linked person)</span>
                <select name="confessorPersonId" defaultValue={String(item?.confessorPersonId ?? '')}>
                  <option value="">None</option>
                  {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                </select>
              </label>
              <label className="governance-field">
                <span>Confessor name (የንስሐ አባት)</span>
                <input name="confessorName" defaultValue={String(item?.confessorName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Contact phone</span>
                <input name="contactPhone" defaultValue={String(item?.contactPhone ?? '')} />
              </label>
              <label className="governance-field">
                <span>Location</span>
                <input name="location" defaultValue={String(item?.location ?? '')} />
              </label>
              <label className="governance-field">
                <span>Officiant</span>
                <input name="officiant" defaultValue={String(item?.officiant ?? '')} />
              </label>
              <label className="governance-field">
                <span>Legacy serial (ተ.ቁ)</span>
                <input name="legacySerialNumber" />
              </label>

              <DualDateField name="eventDate" label="Event date" required />

              {sacramentType === 'Baptism' && (
                <>
                  <DualDateField name="birthDate" label="Birth date (የተወለዱበት ቀን)" />
                  <label className="governance-field">
                    <span>Mother (linked person)</span>
                    <select name="motherPersonId" defaultValue="">
                      <option value="">None</option>
                      {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                    </select>
                  </label>
                  <label className="governance-field">
                    <span>Mother name (የእናት ስም)</span>
                    <input name="motherName" />
                  </label>
                  <label className="governance-field">
                    <span>Birth certificate #</span>
                    <input name="birthCertificateNumber" />
                  </label>
                </>
              )}

              {sacramentType === 'AdultConvertBaptism' && (
                <>
                  <label className="governance-field">
                    <span>Age at baptism (ዕድሜ)</span>
                    <input name="ageAtBaptism" type="number" min={0} max={150} />
                  </label>
                  <label className="governance-field">
                    <span>Previous denomination</span>
                    <input name="previousDenomination" />
                  </label>
                  <label className="governance-field">
                    <span>City (ከተማ)</span>
                    <input name="detailCity" />
                  </label>
                  <label className="governance-field">
                    <span>Sub-city (ክ/ከተማ)</span>
                    <input name="detailSubCity" />
                  </label>
                  <label className="governance-field">
                    <span>Kebele (ቀበሌ)</span>
                    <input name="detailKebele" />
                  </label>
                </>
              )}

              {sacramentType === 'Marriage' && (
                <>
                  <label className="governance-field">
                    <span>Groom Christian name</span>
                    <input name="groomChristianName" />
                  </label>
                  <label className="governance-field">
                    <span>Bride Christian name</span>
                    <input name="brideChristianName" />
                  </label>
                  <label className="governance-field">
                    <span>Marriage certificate #</span>
                    <input name="marriageCertificateNumber" />
                  </label>
                </>
              )}

              {sacramentType === 'Funeral' && (
                <>
                  <label className="governance-field">
                    <span>Age at death (ዕድሜ)</span>
                    <input name="ageAtDeath" type="number" min={0} max={150} />
                  </label>
                  <label className="governance-field">
                    <span>Cause of death</span>
                    <input name="causeOfDeath" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin name</span>
                    <input name="nextOfKinName" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin relationship</span>
                    <input name="nextOfKinRelationship" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin phone</span>
                    <input name="nextOfKinPhone" />
                  </label>
                  <DualDateField name="deathDate" label="Death date (የሞቱበት ቀን)" />
                  <DualDateField name="burialDate" label="Burial date (የተቀበሩበት ቀን)" />
                </>
              )}

              <label className="governance-field">
                <span>Corrects entry ID (append-only)</span>
                <input name="correctsEntryId" defaultValue={String(item?.correctsEntryId ?? '')} />
              </label>
              <label className="governance-field">
                <span>Correction reason</span>
                <input name="correctionReason" />
              </label>
              <label className="governance-field registry-span-full">
                <span>Notes</span>
                <input name="notes" />
              </label>
              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {(mode === 'status' || mode === 'unit' || mode === 'householdMember') && item && (
            <form key={`${mode}-${item.id}`} className="governance-form" onSubmit={(e) => void submitSimpleAction(e)}>
              <h3>{mode === 'status' ? 'Change status' : mode === 'unit' ? 'Associate unit' : 'Add household member'}</h3>
              {mode === 'status' && (
                <>
                  <label className="governance-field">
                    <span>New status</span>
                    <select name="status" defaultValue="Active">
                      {STATUS_LABELS.map((s) => <option key={s} value={s}>{s}</option>)}
                    </select>
                  </label>
                  <DualDateField name="effectiveDate" label="Effective date" required />
                </>
              )}
              {mode === 'unit' && (
                <>
                  <label className="governance-field">
                    <span>Organization unit</span>
                    <select name="organizationUnitId" required defaultValue="">
                      <option value="">Select unit</option>
                      {units.map((u) => <option key={u.id} value={u.id}>{String(u.name)}</option>)}
                    </select>
                  </label>
                  <label className="governance-field">
                    <span>Start date</span>
                    <input name="startDate" type="date" required />
                  </label>
                </>
              )}
              {mode === 'householdMember' && (
                <>
                  <label className="governance-field">
                    <span>Person</span>
                    <select name="personId" required defaultValue="">
                      <option value="">Select person</option>
                      {people.map((p) => <option key={p.id} value={p.id}>{String(p.fullName)}</option>)}
                    </select>
                  </label>
                  <label className="governance-field">
                    <span>Relationship</span>
                    <select name="relationship" defaultValue="Other">
                      {RELATIONSHIP_LABELS.map((r) => <option key={r} value={r}>{r}</option>)}
                    </select>
                  </label>
                </>
              )}
              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
              </div>
            </form>
          )}

          {mode === 'sacramentDetail' && item && (
            <div className="governance-form">
              <h3>{String(item.entryNumber)} — {sacramentLabel(item.type)}</h3>
              <p><strong>Person:</strong> {personName(item.personId)}</p>
              <p><strong>Event date:</strong> {formatDualDate(item.eventDate, item.eventDateDual)}</p>
              <p><strong>Christian name:</strong> {String(item.christianName ?? '—')}</p>
              <p><strong>Confessor:</strong> {String(item.confessorName ?? '—')}</p>
              <p><strong>Phone:</strong> {String(item.contactPhone ?? '—')}</p>
              {item.correctsEntryId ? <p><strong>Corrects entry:</strong> {String(item.correctsEntryId)} ({String(item.correctionReason ?? '')})</p> : null}
              {item.baptismDetail ? (
                <div className="registry-detail-block registry-span-full">
                  <strong>Infant baptism details</strong>
                  <p>Birth date: {String((item.baptismDetail as Row).birthDate ?? '—')} · Mother: {String((item.baptismDetail as Row).motherName ?? '—')} · Certificate #: {String((item.baptismDetail as Row).birthCertificateNumber ?? '—')}</p>
                </div>
              ) : null}
              {item.convertBaptismDetail ? (
                <div className="registry-detail-block registry-span-full">
                  <strong>Convert baptism details</strong>
                  <p>Age: {String((item.convertBaptismDetail as Row).ageAtBaptism ?? '—')} · Previous denomination: {String((item.convertBaptismDetail as Row).previousDenomination ?? '—')} · Address: {[(item.convertBaptismDetail as Row).city, (item.convertBaptismDetail as Row).subCity, (item.convertBaptismDetail as Row).kebele].filter(Boolean).join(' / ') || '—'}</p>
                </div>
              ) : null}
              {item.marriageDetail ? (
                <div className="registry-detail-block registry-span-full">
                  <strong>Marriage details</strong>
                  <p>Groom Christian name: {String((item.marriageDetail as Row).groomChristianName ?? '—')} · Bride Christian name: {String((item.marriageDetail as Row).brideChristianName ?? '—')} · Certificate #: {String((item.marriageDetail as Row).marriageCertificateNumber ?? '—')}</p>
                </div>
              ) : null}
              {item.deathBurialDetail ? (
                <div className="registry-detail-block registry-span-full">
                  <strong>Death &amp; burial details</strong>
                  <p>Age: {String((item.deathBurialDetail as Row).ageAtDeath ?? '—')} · Death date: {String((item.deathBurialDetail as Row).deathDate ?? '—')} · Burial date: {String((item.deathBurialDetail as Row).burialDate ?? '—')} · Cause: {String((item.deathBurialDetail as Row).causeOfDeath ?? '—')}</p>
                  <p>Next of kin: {String((item.deathBurialDetail as Row).nextOfKinName ?? '—')} ({String((item.deathBurialDetail as Row).nextOfKinRelationship ?? '—')}) · {String((item.deathBurialDetail as Row).nextOfKinPhone ?? '—')}</p>
                </div>
              ) : null}
              <div className="registry-actions-row registry-span-full">
                {canCreate && (
                  <button
                    className="governance-primary"
                    type="button"
                    onClick={() => open('new', { id: item.id, correctsEntryId: item.id, entryNumber: item.entryNumber, type: item.type, personId: item.personId, relatedPersonId: item.relatedPersonId, householdId: item.householdId })}
                  >
                    Append correction
                  </button>
                )}
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Close</button>
              </div>
            </div>
          )}

          {mode === 'history' && item && (
            <div className="governance-form">
              <h3>Membership history</h3>
              <div className="registry-span-full">
                {history.map((entry) => (
                  <p key={entry.id}>
                    {String(entry.kind)} · {String(entry.effectiveDate ?? entry.startDate)} ·{' '}
                    {entry.kind === 'Status' ? enumLabel(entry.status, STATUS_LABELS) : unitName(entry.organizationUnitId)}
                    {entry.kind === 'Unit' && !entry.endDate && canEdit && (
                      <> <button className="governance-action" disabled={busy} onClick={() => void endTerm(entry)}>End</button></>
                    )}
                  </p>
                ))}
                {!history.length && <p className="governance-muted">No history entries.</p>}
              </div>
              <button className="governance-action" onClick={() => setMode(null)}>Close</button>
            </div>
          )}

          {mode === 'householdList' && item && (
            <div className="governance-form">
              <h3>Household members ({history.length})</h3>
              <div className="registry-span-full">
                {history.map((entry) => (
                  <p key={entry.id}>
                    {personName(entry.personId)} · {enumLabel(entry.relationship, RELATIONSHIP_LABELS)}
                  </p>
                ))}
                {!history.length && <p className="governance-muted">No household members listed.</p>}
              </div>
              <div className="registry-actions-row registry-span-full">
                {canCreate && <button className="governance-primary" onClick={() => open('householdMember', item)}>Add member</button>}
                <button className="governance-action" onClick={() => setMode(null)}>Close</button>
              </div>
            </div>
          )}

          <div className="governance-table-wrap">
            <table className="governance-table">
              <thead>
                <tr>
                  {selected.columns.map((c) => <th key={c.key}>{c.label}</th>)}
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.id}>
                    {selected.columns.map((c) => <td key={c.key}>{displayCell(c.key, row)}</td>)}
                    <td>
                      <div className="registry-actions-row">
                        {canEdit && selected.id !== 'sacraments' && (
                          <button className="governance-action" onClick={() => open('edit', row)}>Edit</button>
                        )}
                        {selected.id === 'memberships' && (
                          <>
                            <button className="governance-action" onClick={() => open('profile', row)}>Profile</button>
                            <button className="governance-action" onClick={() => open('history', row)}>History</button>
                            {canEdit && (
                              <>
                                <button className="governance-action" onClick={() => open('status', row)}>Status</button>
                                <button className="governance-action" onClick={() => open('unit', row)}>Associate unit</button>
                              </>
                            )}
                          </>
                        )}
                        {selected.id === 'households' && (
                          <>
                            {canCreate && <button className="governance-action" onClick={() => open('householdMember', row)}>Add member</button>}
                            <button className="governance-action" onClick={() => open('householdList', row)}>Members</button>
                          </>
                        )}
                        {selected.id === 'sacraments' && (
                          <>
                            <button className="governance-action" onClick={() => open('sacramentDetail', row)}>Details</button>
                            {canCreate && (
                              <button
                                className="governance-action"
                                onClick={() => open('new', { id: row.id, correctsEntryId: row.id, entryNumber: row.entryNumber, type: row.type, personId: row.personId, relatedPersonId: row.relatedPersonId, householdId: row.householdId })}
                              >
                                Correction
                              </button>
                            )}
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
                {!rows.length && (
                  <tr>
                    <td className="governance-empty" colSpan={selected.columns.length + 1}>No records found.</td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </>
      )}
    </div>
  );
}
