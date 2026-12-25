import { RecordTable } from './ui/RecordTable';
import { useEffect, useRef, useState, type FormEvent } from 'react';
import { createPortal } from 'react-dom';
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
  const d = dual as DualDateDto | null | undefined;
  const eth = d?.ethiopian?.formattedAm;
  if (gregorian) return String(gregorian);
  return eth || '—';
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

function RegistryDatePicker({ name, value, onChange, label, required = false }: { name: string; value: string; onChange: (value: string) => void; label: string; required?: boolean }) {
  const trigger = useRef<HTMLButtonElement>(null);
  const [open, setOpen] = useState(false);
  const [periodPicker, setPeriodPicker] = useState<'month' | 'year' | null>(null);
  const currentYearButton = useRef<HTMLButtonElement>(null);
  const [position, setPosition] = useState({ top: 0, left: 0, width: 288 });
  const [month, setMonth] = useState(() => {
    const date = value ? new Date(`${value}T12:00:00`) : new Date();
    return new Date(date.getFullYear(), date.getMonth(), 1);
  });
  const selected = value ? new Date(`${value}T12:00:00`) : null;
  const firstWeekday = new Date(month.getFullYear(), month.getMonth(), 1).getDay();
  const daysInMonth = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  const updatePosition = () => {
    const rect = trigger.current?.getBoundingClientRect();
    if (!rect) return;
    const width = Math.min(304, window.innerWidth - 24);
    setPosition({ top: Math.min(rect.bottom + 8, window.innerHeight - 340), left: Math.max(12, Math.min(rect.left, window.innerWidth - width - 12)), width });
  };
  useEffect(() => {
    if (!open) return;
    updatePosition();
    const closeOutside = (event: PointerEvent) => {
      if (!trigger.current?.contains(event.target as Node) && !(event.target as Element).closest?.('.registry-calendar-popover')) setOpen(false);
    };
    const closeEscape = (event: KeyboardEvent) => { if (event.key === 'Escape') { setOpen(false); trigger.current?.focus(); } };
    window.addEventListener('resize', updatePosition);
    window.addEventListener('scroll', updatePosition, true);
    document.addEventListener('pointerdown', closeOutside);
    document.addEventListener('keydown', closeEscape);
    return () => {
      window.removeEventListener('resize', updatePosition);
      window.removeEventListener('scroll', updatePosition, true);
      document.removeEventListener('pointerdown', closeOutside);
      document.removeEventListener('keydown', closeEscape);
    };
  }, [open]);
  useEffect(() => {
    if (periodPicker === 'year' && currentYearButton.current?.parentElement) {
      const panel = currentYearButton.current.parentElement;
      panel.scrollTop = currentYearButton.current.offsetTop - panel.clientHeight / 2;
    }
  }, [periodPicker]);
  const chooseDay = (day: number) => {
    const date = new Date(month.getFullYear(), month.getMonth(), day);
    onChange(`${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`);
    setOpen(false);
  };
  const displayValue = selected ? selected.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' }) : '';
  return <>
    <input type="hidden" name={name} value={value} />
    <button ref={trigger} type="button" className="registry-date-trigger" aria-label={`${label}${displayValue ? `, ${displayValue}` : ''}`} aria-required={required || undefined} aria-haspopup="dialog" aria-expanded={open} onClick={() => { if (!open) updatePosition(); setOpen(!open); }}>
      <span className={value ? '' : 'is-placeholder'}>{displayValue || 'Select date'}</span>
      <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><rect x="3" y="4.5" width="14" height="13" rx="2"/><path d="M6.5 2.8v3.4M13.5 2.8v3.4M3 8h14"/></svg>
    </button>
    {open && typeof document !== 'undefined' && createPortal(<div className="registry-calendar-popover" role="dialog" aria-label={`${label} calendar`} style={{ top: position.top, left: position.left, width: position.width }}>
      <div className="registry-calendar-header">
        {periodPicker ? <span className="registry-calendar-header-spacer" aria-hidden="true" /> : <button type="button" aria-label="Previous month" onClick={() => setMonth(new Date(month.getFullYear(), month.getMonth() - 1, 1))}>‹</button>}
        <div className="registry-calendar-period">
          <button type="button" aria-label="Choose month" aria-expanded={periodPicker === 'month'} onClick={() => setPeriodPicker(periodPicker === 'month' ? null : 'month')}>
            {month.toLocaleDateString(undefined, { month: 'long' })}<svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><path d="m5 7.5 5 5 5-5" /></svg>
          </button>
          <button type="button" aria-label="Choose year" aria-expanded={periodPicker === 'year'} onClick={() => setPeriodPicker(periodPicker === 'year' ? null : 'year')}>
            {month.getFullYear()}<svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><path d="m5 7.5 5 5 5-5" /></svg>
          </button>
        </div>
        {periodPicker ? <span className="registry-calendar-header-spacer" aria-hidden="true" /> : <button type="button" aria-label="Next month" onClick={() => setMonth(new Date(month.getFullYear(), month.getMonth() + 1, 1))}>›</button>}
      </div>
      {periodPicker ? <div className={`registry-calendar-period-panel is-${periodPicker}`} role="group" aria-label={`Choose ${periodPicker}`}>
        {periodPicker === 'month'
          ? Array.from({ length: 12 }, (_, index) => <button type="button" key={index} className={month.getMonth() === index ? 'is-current' : ''} onClick={() => { setMonth(new Date(month.getFullYear(), index, 1)); setPeriodPicker(null); }}>{new Date(2000, index, 1).toLocaleDateString(undefined, { month: 'short' })}</button>)
          : Array.from({ length: 201 }, (_, index) => 1900 + index).map(year => <button ref={year === month.getFullYear() ? currentYearButton : undefined} type="button" key={year} className={month.getFullYear() === year ? 'is-current' : ''} onClick={() => { setMonth(new Date(year, month.getMonth(), 1)); setPeriodPicker(null); }}>{year}</button>)}
      </div> : <div className="registry-calendar-grid" role="grid">
        {['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa'].map(day => <span className="registry-calendar-weekday" key={day}>{day}</span>)}
        {Array.from({ length: firstWeekday }, (_, index) => <span className="registry-calendar-empty" key={`empty-${index}`} />)}
        {Array.from({ length: daysInMonth }, (_, index) => {
          const day = index + 1;
          const isSelected = selected?.getFullYear() === month.getFullYear() && selected?.getMonth() === month.getMonth() && selected?.getDate() === day;
          const isToday = new Date().toDateString() === new Date(month.getFullYear(), month.getMonth(), day).toDateString();
          return <button type="button" role="gridcell" aria-selected={isSelected} className={`${isSelected ? 'is-selected' : ''} ${isToday ? 'is-today' : ''}`} key={day} onClick={() => chooseDay(day)}>{day}</button>;
        })}
      </div>}
      <div className="registry-calendar-footer"><button type="button" onClick={() => { const today = new Date(); setMonth(new Date(today.getFullYear(), today.getMonth(), 1)); onChange(`${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`); setOpen(false); }}>Today</button><button type="button" onClick={() => setOpen(false)}>Close</button></div>
    </div>, trigger.current?.closest('dialog') ?? document.body)}
  </>;
}

function DualDateField({ name, label, defaultValue = '', required = false }: DualDateFieldProps) {
  const [value, setValue] = useState(defaultValue);
  return (
    <div className="registry-dual-date registry-single-date registry-span-full">
      <label className="governance-field">
        <span className="registry-date-label">{label}{name === 'endedDate' && <small className="registry-required-badge">Required if inactive</small>}</span>
        <RegistryDatePicker name={name} value={value} onChange={setValue} label={label} required={required} />
      </label>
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
  const [sacramentStep, setSacramentStep] = useState(0);
  const [numberCopied, setNumberCopied] = useState(false);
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

  useEffect(() => {
    const closeOutside = (event: PointerEvent) => {
      const target = event.target as Node | null;
      document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach(menu => {
        if (target && !menu.contains(target)) menu.removeAttribute('open');
      });
    };
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key !== 'Escape') return;
      document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach(menu => {
        menu.removeAttribute('open');
        menu.querySelector('summary')?.focus();
      });
    };
    document.addEventListener('pointerdown', closeOutside);
    document.addEventListener('keydown', closeOnEscape);
    return () => {
      document.removeEventListener('pointerdown', closeOutside);
      document.removeEventListener('keydown', closeOnEscape);
    };
  }, []);

  function goToSacramentStep(step: number) {
    if (sacramentStep === 0 && step > 0) {
      const form = document.querySelector<HTMLFormElement>('.sacrament-wizard');
      const data = form ? new FormData(form) : null;
      if (!String(data?.get('personId') ?? '').trim()) { setError('Select the person for this sacrament entry.'); return; }
      if (!data || !readDualInput(data, 'eventDate')) { setError('Select the event date.'); return; }
    }
    setError('');
    setSacramentStep(step);
  }

  function open(next: Mode, row: Row | null = null) {
    setNumberCopied(false);
    setMode(next);
    setItem(row);
    setError('');
    setNotice('');
    setHistory([]);
    setProfile(null);
    if (next === 'new' && sectionId === 'sacraments') {
      setSacramentType(row?.type ? String(row.type) : 'Baptism');
      setSacramentStep(0);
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
      setError('Select the joined date.');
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
    if (!String(data.get('personId') ?? '').trim()) {
      setError('Select the person for this sacrament entry.');
      setSacramentStep(0);
      return;
    }
    if (!eventDateInput) {
      setError('Select the event date.');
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
        setError('Select the effective date.');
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
            <RegistryFloatingForm section={selected.label} mode={mode === 'edit' ? 'edit' : 'new'} size={mode === 'edit' ? 'compact' : 'form'} title={mode === 'edit' ? 'Edit parish membership' : undefined} contextDescription={mode === 'edit' ? 'Update the member number, household link, or current status.' : undefined} navSections={mode === 'edit' ? ['Membership details'] : undefined} busy={busy} error={error} onClose={() => setMode(null)}>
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
                      <option value="" disabled>Select status</option>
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
              <div className="registry-actions-row registry-span-full">
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
                <button className="governance-primary" disabled={busy}>{mode === 'new' ? 'Save member' : 'Save changes'}</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {mode === 'profile' && item && profile && (
            <RegistryFloatingForm section="Members" mode="edit" size="medium" title="Member profile" description={`Profile details for ${personName(item.personId)}.`} contextDescription="Personal details and parish information for this member." navSections={["Profile details"]} busy={busy} error={error} onClose={() => setMode(null)}>
            <form key={`profile-${item.id}`} className="governance-form" onSubmit={(e) => void submitProfile(e)}>
              <label className="governance-field">
                <span>Christian name (ስመ ክርስትና)</span>
                <input placeholder="Enter Christian name" name="christianName" defaultValue={String(profile.christianName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Marital status (የጋብቻ ሁኔታ)</span>
                <select name="maritalStatus" defaultValue={enumLabel(profile.maritalStatus ?? 'Unknown', MARITAL_LABELS)}>
                      <option value="" disabled>Select marital status</option>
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
                <input placeholder="Enter confessor name" name="confessorName" defaultValue={String(profile.confessorName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Education level (የት/ት ደረጃ)</span>
                <input placeholder="Enter education level" name="educationLevel" defaultValue={String(profile.educationLevel ?? '')} />
              </label>
              <label className="governance-field">
                <span>Field of study (የተመረቁበት ሙያ)</span>
                <input placeholder="Enter field of study" name="fieldOfStudy" defaultValue={String(profile.fieldOfStudy ?? '')} />
              </label>
              <label className="governance-field">
                <span>Occupation (ሥራ)</span>
                <input placeholder="Enter occupation" name="occupation" defaultValue={String(profile.occupation ?? '')} />
              </label>
              <label className="governance-field">
                <span>City (ከተማ)</span>
                <input placeholder="Enter city" name="city" defaultValue={String(profile.city ?? '')} />
              </label>
              <label className="governance-field">
                <span>Sub-city (ክ/ከተማ)</span>
                <input placeholder="Enter sub-city" name="subCity" defaultValue={String(profile.subCity ?? '')} />
              </label>
              <label className="governance-field">
                <span>Kebele (ቀበሌ)</span>
                <input placeholder="Enter kebele" name="kebele" defaultValue={String(profile.kebele ?? '')} />
              </label>
              <label className="governance-field">
                <span>Secondary phone (አማራጭ-2)</span>
                <input placeholder="Enter secondary phone number" name="secondaryPhone" defaultValue={String(profile.secondaryPhone ?? '')} />
              </label>
              <label className="governance-field">
                <span>Legacy family size (Excel snapshot)</span>
                <input placeholder="Enter family size" name="legacyFamilySize" type="number" min={0} defaultValue={String(profile.legacyFamilySize ?? '')} />
              </label>
              <div className="registry-actions-row registry-span-full">
                {canEdit && <button className="governance-primary" disabled={busy}>Save profile</button>}
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Close</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {sectionId === 'households' && (mode === 'new' || mode === 'edit') && (
            <RegistryFloatingForm section={selected.label} mode={mode === 'edit' ? 'edit' : 'new'} size={mode === 'edit' ? 'medium' : 'form'} title={mode === 'edit' ? 'Edit household' : undefined} contextDescription={mode === 'edit' ? 'Update household details and its primary contact.' : undefined} navSections={mode === 'edit' ? ['Household details'] : undefined} busy={busy} error={error} onClose={() => setMode(null)}>
              <form key={`hh-${mode}-${item?.id ?? 'new'}`} className="governance-form" onSubmit={(e) => void submitHousehold(e)}>
              <label className="governance-field">
                <span>Household number {mode === 'new' ? '(blank = auto)' : ''}</span>
                <input placeholder="Enter household number (optional for new records)" name="householdNumber" defaultValue={String(item?.householdNumber ?? '')} required={mode === 'edit'} />
              </label>
              <label className="governance-field">
                <span>Name</span>
                <input placeholder="Enter household name" name="name" defaultValue={String(item?.name ?? '')} required />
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
                <input placeholder="Enter street address" name="address" defaultValue={String(item?.address ?? '')} />
              </label>
              <label className="governance-field">
                <span>City (ከተማ)</span>
                <input placeholder="Enter city" name="city" defaultValue={String(item?.city ?? '')} />
              </label>
              <label className="governance-field">
                <span>Sub-city (ክ/ከተማ)</span>
                <input placeholder="Enter sub-city" name="subCity" defaultValue={String(item?.subCity ?? '')} />
              </label>
              <label className="governance-field">
                <span>Kebele (ቀበሌ)</span>
                <input placeholder="Enter kebele" name="kebele" defaultValue={String(item?.kebele ?? '')} />
              </label>
              <label className="governance-field">
                <span>Phone</span>
                <input placeholder="Enter phone number" name="phone" defaultValue={String(item?.phone ?? '')} />
              </label>
              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {sectionId === 'sacraments' && mode === 'new' && (
            <RegistryFloatingForm section={selected.label} mode="new" title={item?.correctsEntryId ? 'Edit sacrament entry' : undefined} description={item?.correctsEntryId ? 'Changes are saved as a new correction to the original entry.' : undefined} navSections={['Entry details', 'Sacrament details', 'Review & notes']} activeSection={sacramentStep} onSectionSelect={goToSacramentStep} busy={busy} error={error} onClose={() => setMode(null)}>
              <form key={`sac-${item?.id ?? 'new'}`} className="governance-form sacrament-wizard" noValidate onSubmit={(e) => void submitSacrament(e)}>
              <div className="sacrament-wizard-progress registry-span-full" aria-label={`Step ${sacramentStep + 1} of 3`}>
                <div><span>Step {sacramentStep + 1} of 3</span><strong>{['Entry details', 'Sacrament details', 'Review & notes'][sacramentStep]}</strong></div>
                <div className="sacrament-wizard-track"><span style={{ width: `${((sacramentStep + 1) / 3) * 100}%` }} /></div>
              </div>
              <div className="sacrament-wizard-step registry-span-full" hidden={sacramentStep !== 0}>
              <label className="governance-field">
                <span>Entry number (blank = auto)</span>
                <input placeholder="Enter entry number (optional)" name="entryNumber" />
              </label>
              <label className="governance-field">
                <span>Register type</span>
                <select name="type" value={sacramentType} onChange={(e) => setSacramentType(e.target.value)}>
                      <option value="" disabled>Select register type</option>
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
              <DualDateField name="eventDate" label="Event date" required />
              </div>

              <div className="sacrament-wizard-step registry-span-full" hidden={sacramentStep !== 1}>
              <label className="governance-field">
                <span>Christian name (ስመ ክርስትና)</span>
                <input placeholder="Enter Christian name" name="christianName" defaultValue={String(item?.christianName ?? '')} />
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
                <input placeholder="Enter confessor name" name="confessorName" defaultValue={String(item?.confessorName ?? '')} />
              </label>
              <label className="governance-field">
                <span>Contact phone</span>
                <input placeholder="Enter contact phone number" name="contactPhone" defaultValue={String(item?.contactPhone ?? '')} />
              </label>
              <label className="governance-field">
                <span>Location</span>
                <input placeholder="Enter event location" name="location" defaultValue={String(item?.location ?? '')} />
              </label>
              <label className="governance-field">
                <span>Officiant</span>
                <input placeholder="Enter officiant name" name="officiant" defaultValue={String(item?.officiant ?? '')} />
              </label>
              <label className="governance-field">
                <span>Legacy serial (ተ.ቁ)</span>
                <input placeholder="Enter legacy serial number" name="legacySerialNumber" />
              </label>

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
                    <input placeholder="Enter mother name" name="motherName" />
                  </label>
                  <label className="governance-field">
                    <span>Birth certificate #</span>
                    <input placeholder="Enter birth certificate number" name="birthCertificateNumber" />
                  </label>
                </>
              )}

              {sacramentType === 'AdultConvertBaptism' && (
                <>
                  <label className="governance-field">
                    <span>Age at baptism (ዕድሜ)</span>
                    <input placeholder="Enter age at baptism" name="ageAtBaptism" type="number" min={0} max={150} />
                  </label>
                  <label className="governance-field">
                    <span>Previous denomination</span>
                    <input placeholder="Enter previous denomination" name="previousDenomination" />
                  </label>
                  <label className="governance-field">
                    <span>City (ከተማ)</span>
                    <input placeholder="Enter city" name="detailCity" />
                  </label>
                  <label className="governance-field">
                    <span>Sub-city (ክ/ከተማ)</span>
                    <input placeholder="Enter sub-city" name="detailSubCity" />
                  </label>
                  <label className="governance-field">
                    <span>Kebele (ቀበሌ)</span>
                    <input placeholder="Enter kebele" name="detailKebele" />
                  </label>
                </>
              )}

              {sacramentType === 'Marriage' && (
                <>
                  <label className="governance-field">
                    <span>Groom Christian name</span>
                    <input placeholder="Enter groom’s Christian name" name="groomChristianName" />
                  </label>
                  <label className="governance-field">
                    <span>Bride Christian name</span>
                    <input placeholder="Enter bride’s Christian name" name="brideChristianName" />
                  </label>
                  <label className="governance-field">
                    <span>Marriage certificate #</span>
                    <input placeholder="Enter marriage certificate number" name="marriageCertificateNumber" />
                  </label>
                </>
              )}

              {sacramentType === 'Funeral' && (
                <>
                  <label className="governance-field">
                    <span>Age at death (ዕድሜ)</span>
                    <input placeholder="Enter age at death" name="ageAtDeath" type="number" min={0} max={150} />
                  </label>
                  <label className="governance-field">
                    <span>Cause of death</span>
                    <input placeholder="Enter cause of death" name="causeOfDeath" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin name</span>
                    <input placeholder="Enter next of kin name" name="nextOfKinName" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin relationship</span>
                    <input placeholder="Enter relationship to deceased" name="nextOfKinRelationship" />
                  </label>
                  <label className="governance-field">
                    <span>Next of kin phone</span>
                    <input placeholder="Enter next of kin phone number" name="nextOfKinPhone" />
                  </label>
                  <DualDateField name="deathDate" label="Death date (የሞቱበት ቀን)" />
                  <DualDateField name="burialDate" label="Burial date (የተቀበሩበት ቀን)" />
                </>
              )}
              </div>

              <div className="sacrament-wizard-step registry-span-full" hidden={sacramentStep !== 2}>
              <label className="governance-field">
                <span>Corrects entry ID (append-only)</span>
                <input placeholder="Enter original entry ID" name="correctsEntryId" defaultValue={String(item?.correctsEntryId ?? '')} />
              </label>
              <label className="governance-field">
                <span>Correction reason</span>
                <input placeholder="Enter reason for correction" name="correctionReason" />
              </label>
              <label className="governance-field registry-span-full">
                <span>Notes</span>
                <input placeholder="Enter additional notes" name="notes" />
              </label>
              </div>
              <div className="registry-actions-row registry-span-full">
                <button className="governance-action" type="button" onClick={() => sacramentStep > 0 ? (setError(''), setSacramentStep(sacramentStep - 1)) : setMode(null)}>{sacramentStep > 0 ? 'Back' : 'Cancel'}</button>
                {sacramentStep < 2
                  ? <button className="governance-primary" type="button" onClick={() => goToSacramentStep(sacramentStep + 1)}>Continue</button>
                  : <button className="governance-primary" disabled={busy}>Save entry</button>}
              </div>
            </form></RegistryFloatingForm>
          )}

          {(mode === 'status' || mode === 'unit' || mode === 'householdMember') && item && (
            <RegistryFloatingForm section={selected.label} mode="edit" size="compact" title={mode === 'status' ? 'Change member status' : mode === 'unit' ? 'Associate organization unit' : 'Add household member'} description={mode === 'status' ? 'Update the member’s parish status and effective date.' : mode === 'unit' ? 'Link this member to an organization unit.' : 'Add a person to this household.'} contextDescription={mode === 'status' ? 'Record a member’s current standing in the parish.' : mode === 'unit' ? 'Connect this member with a church organization unit.' : 'Choose the person and their relationship to the household.'} navSections={[mode === 'status' ? 'Status' : mode === 'unit' ? 'Unit assignment' : 'Member details']} busy={busy} error={error} onClose={() => setMode(null)}>
            <form key={`${mode}-${item.id}`} className="governance-form" onSubmit={(e) => void submitSimpleAction(e)}>
              {mode === 'status' && (
                <>
                  <label className="governance-field">
                    <span>New status</span>
                    <select name="status" defaultValue="Active">
                      <option value="" disabled>Select status</option>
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
                      <option value="" disabled>Select relationship</option>
                      {RELATIONSHIP_LABELS.map((r) => <option key={r} value={r}>{r}</option>)}
                    </select>
                  </label>
                </>
              )}
              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Cancel</button>
              </div>
            </form></RegistryFloatingForm>
          )}

          {mode === 'sacramentDetail' && item && (
            <RegistryFloatingForm section={selected.label} mode="edit" size="medium" title="Sacrament details" description="Review this sacrament register entry and its related information." busy={busy} error={error} onClose={() => setMode(null)}>
            <div className="governance-form">
              <p className="registry-detail-identity"><strong>{String(item.entryNumber)}</strong><span>{sacramentLabel(item.type)}</span></p>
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
                <button className="governance-primary" type="button" onClick={() => {
                  if (!navigator.clipboard?.writeText) { setError('Clipboard is unavailable in this browser.'); return; }
                  void navigator.clipboard.writeText(String(item.entryNumber ?? '')).then(() => { setNumberCopied(true); setError(''); }).catch(() => setError('Could not copy the entry number.'));
                }}>{numberCopied ? 'Number copied' : 'Copy number'}</button>
                <button className="governance-action" type="button" onClick={() => setMode(null)}>Close</button>
              </div>
            </div></RegistryFloatingForm>
          )}

          {mode === 'history' && item && (
            <RegistryFloatingForm section="Members" mode="edit" size="compact" title="Membership history" description={`Status and unit history for ${personName(item.personId)}.`} contextDescription="A timeline of membership status and unit changes." navSections={["History"]} busy={busy} error={error} onClose={() => setMode(null)}>
            <div className="governance-form">
              <div className="registry-span-full registry-history-list">
                {history.map((entry) => (
                  <article key={entry.id}>
                    <span className="registry-history-kind">{String(entry.kind)}</span>
                    <strong>{entry.kind === 'Status' ? enumLabel(entry.status, STATUS_LABELS) : unitName(entry.organizationUnitId)}</strong>
                    <time>{String(entry.effectiveDate ?? entry.startDate)}</time>
                    {entry.kind === 'Unit' && !entry.endDate && canEdit && (
                      <button className="governance-action" disabled={busy} onClick={() => void endTerm(entry)}>End unit term</button>
                    )}
                  </article>
                ))}
                {!history.length && <p className="governance-muted">No history entries yet.</p>}
              </div>
              <button className="governance-action" onClick={() => setMode(null)}>Close</button>
            </div></RegistryFloatingForm>
          )}

          {mode === 'householdList' && item && (
            <RegistryFloatingForm section="Households" mode="edit" size="compact" title={`Household members (${history.length})`} description={`Members currently linked to ${String(item.name ?? item.householdNumber ?? 'this household')}.`} contextDescription="Review the people linked to this household." navSections={["Members"]} busy={busy} error={error} onClose={() => setMode(null)}>
            <div className="governance-form">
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
            </div></RegistryFloatingForm>
          )}

          <RecordTable key={selected.id}><table className="governance-table">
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
                      <details className="registry-action-menu" onToggle={event => {
                        const menu = event.currentTarget;
                        if (!menu.open) return;
                        const summary = menu.querySelector('summary');
                        const panel = menu.querySelector<HTMLElement>('.registry-action-menu-panel');
                        if (!summary || !panel) return;
                        const rect = summary.getBoundingClientRect();
                        const panelWidth = panel.offsetWidth;
                        const panelHeight = panel.offsetHeight;
                        panel.style.top = `${Math.max(8, Math.min(rect.bottom + 5, window.innerHeight - panelHeight - 8))}px`;
                        panel.style.left = `${Math.max(8, Math.min(rect.right - panelWidth, window.innerWidth - panelWidth - 8))}px`;
                      }}>
                        <summary aria-label={`${selected.label} row actions`} title="Actions"><span aria-hidden="true">⋯</span></summary>
                        <div className="registry-action-menu-panel" role="menu">
                          {selected.id === 'memberships' && <>
                            <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('profile', row); }}>Profile</button>
                            {canEdit && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('edit', row); }}>Edit</button>}
                            <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('history', row); }}>History</button>
                            {canEdit && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('status', row); }}>Status</button>}
                            {canEdit && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('unit', row); }}>Associate unit</button>}
                          </>}
                          {selected.id === 'households' && <>
                            <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('householdList', row); }}>Members</button>
                            {canEdit && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('edit', row); }}>Edit</button>}
                            {canCreate && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('householdMember', row); }}>Add member</button>}
                          </>}
                          {selected.id === 'sacraments' && <>
                            <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('sacramentDetail', row); }}>Details</button>
                            {canCreate && <button type="button" role="menuitem" onClick={event => { event.currentTarget.closest('details')?.removeAttribute('open'); open('new', { id: row.id, correctsEntryId: row.id, entryNumber: row.entryNumber, type: row.type, personId: row.personId, relatedPersonId: row.relatedPersonId, householdId: row.householdId }); }}>Edit</button>}
                          </>}
                        </div>
                      </details>
                    </td>
                  </tr>
                ))}
                {!rows.length && (
                  <tr>
                    <td className="governance-empty" colSpan={selected.columns.length + 1}>No records found.</td>
                  </tr>
                )}
              </tbody>
            </table></RecordTable>
        </>
      )}
    </div>
  );
}
