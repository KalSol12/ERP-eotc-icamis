import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { getParishData, saveParishData } from '../../api';
import { useTranslation } from '../../i18n';
import { RegistryFloatingForm } from '../ui/RegistryFloatingForm';
import {
  SACRAMENT_OPTIONS,
  formatDate,
  formatDateTime,
  formatDualDate,
  sacramentLabel,
  sacramentShortLabel,
  textOrDash,
  todayIso,
} from './helpers';
import { MemberPicker, type PickedPerson } from './MemberPicker';
import { ParishDialog } from './ParishDialog';
import { RowMenu } from './RowMenu';
import type { HouseholdSummary, SacramentDetail, SacramentEntry, SacramentType } from './types';

type Props = {
  accessToken: string;
  permissions: string[];
  revision: number;
  onSaved: (notice: string) => void;
};

type FormState = { entry: SacramentEntry | null } | null;

function SacramentFormDialog({ accessToken, source, onClose, onSaved }: {
  accessToken: string;
  source: SacramentEntry | null;
  onClose: () => void;
  onSaved: (notice: string) => void;
}) {
  const { t } = useTranslation();
  const form = t.parish.sacraments.form;
  const sacramentLabels = t.parish.labels.sacrament;
  const sacramentShort = t.parish.labels.sacramentShort;
  const isCorrection = source !== null;
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [type, setType] = useState<SacramentType>((source?.type as SacramentType) ?? 'Baptism');
  const [person, setPerson] = useState<PickedPerson | null>(
    source?.personId ? { personId: source.personId, label: source.personName ?? source.personId } : null,
  );
  const [relatedPerson, setRelatedPerson] = useState<PickedPerson | null>(
    source?.relatedPersonId ? { personId: source.relatedPersonId, label: source.relatedPersonName ?? source.relatedPersonId } : null,
  );
  const [eventDate, setEventDate] = useState(source?.eventDate?.slice(0, 10) ?? todayIso());
  const [households, setHouseholds] = useState<HouseholdSummary[]>([]);
  const [householdId, setHouseholdId] = useState(source?.householdId ?? '');

  useEffect(() => {
    let active = true;
    void getParishData<HouseholdSummary[]>('households', accessToken)
      .then((rows) => { if (active) setHouseholds(rows); })
      .catch(() => {});
    return () => { active = false; };
  }, [accessToken]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    const number = (key: string) => {
      const raw = value(key);
      return raw === '' ? null : Number(raw);
    };
    if (!person) {
      setError(form.errorPerson);
      return;
    }
    if (!eventDate) {
      setError(form.errorEventDate);
      return;
    }
    const correctionReason = value('correctionReason');
    if (isCorrection && !correctionReason) {
      setError(form.errorCorrectionReason);
      return;
    }

    const body: Record<string, unknown> = {
      entryNumber: value('entryNumber') || null,
      type,
      personId: person.personId,
      relatedPersonId: relatedPerson?.personId ?? null,
      householdId: householdId || null,
      eventDate,
      location: value('location') || null,
      officiant: value('officiant') || null,
      christianName: value('christianName') || null,
      confessorPersonId: null,
      confessorName: value('confessorName') || null,
      contactPhone: value('contactPhone') || null,
      legacySerialNumber: value('legacySerialNumber') || null,
      correctsEntryId: isCorrection ? source!.id : null,
      correctionReason: isCorrection ? correctionReason : null,
      notes: value('notes') || null,
    };

    if (type === 'Baptism') {
      const birthDate = value('birthDate') || null;
      if (birthDate && birthDate > eventDate) {
        setError('The baptism date cannot precede the birth date.');
        return;
      }
      body.baptismDetail = {
        birthDate,
        birthDateInput: birthDate ? { gregorian: birthDate, ethiopian: null } : null,
        motherPersonId: null,
        motherName: value('motherName') || null,
        birthCertificateNumber: value('birthCertificateNumber') || null,
      };
    } else if (type === 'AdultConvertBaptism') {
      body.convertBaptismDetail = {
        ageAtBaptism: number('ageAtBaptism'),
        previousDenomination: value('previousDenomination') || null,
        city: value('detailCity') || null,
        subCity: value('detailSubCity') || null,
        kebele: value('detailKebele') || null,
      };
    } else if (type === 'Marriage') {
      body.marriageDetail = {
        groomChristianName: value('groomChristianName') || null,
        brideChristianName: value('brideChristianName') || null,
        marriageCertificateNumber: value('marriageCertificateNumber') || null,
      };
    } else if (type === 'Funeral') {
      const deathDate = value('deathDate') || null;
      const burialDate = value('burialDate') || null;
      if (deathDate && burialDate && burialDate < deathDate) {
        setError('The burial date cannot precede the death date.');
        return;
      }
      body.deathBurialDetail = {
        ageAtDeath: number('ageAtDeath'),
        deathDate,
        deathDateInput: deathDate ? { gregorian: deathDate, ethiopian: null } : null,
        burialDate,
        burialDateInput: burialDate ? { gregorian: burialDate, ethiopian: null } : null,
        causeOfDeath: value('causeOfDeath') || null,
        nextOfKinName: value('nextOfKinName') || null,
        nextOfKinRelationship: value('nextOfKinRelationship') || null,
        nextOfKinPhone: value('nextOfKinPhone') || null,
      };
    }

    setBusy(true);
    setError('');
    try {
      await saveParishData('sacraments', 'POST', body, accessToken);
      onSaved(isCorrection
        ? 'Correction recorded. The original entry is preserved and linked to the correction.'
        : 'Sacrament record registered.');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to save the sacrament record.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <RegistryFloatingForm
      section="Sacrament register"
      mode={isCorrection ? 'edit' : 'new'}
      size="form"
      title={isCorrection ? 'Correct sacrament record' : 'Register sacrament record'}
      description={isCorrection
        ? `The correction is saved as a new entry linked to ${source!.entryNumber}. The original record is never overwritten.`
        : 'Enter a sacramental register entry from the parish registers.'}
      contextDescription={isCorrection
        ? 'Append-only corrections keep both the original and corrected record.'
        : 'Baptism, marriage, death and burial, convert baptism and catechumen registers.'}
      navSections={['Entry details', 'Sacrament details', 'Notes & correction']}
      busy={busy}
      error={error}
      onClose={onClose}
    >
      <form className="governance-form" onSubmit={(event) => void submit(event)} noValidate>
        <div className="registry-form-section-heading registry-span-full" data-registry-section="0" tabIndex={-1}>
          <h3>Entry details</h3>
          <p>Who the record belongs to, which register it is in, and when the event took place.</p>
        </div>
        {isCorrection ? (
          <div className="registry-span-full pp-info-strip">
            <span>Corrects entry</span>
            <strong>{source!.entryNumber} · {sacramentShortLabel(source!.type)}</strong>
          </div>
        ) : null}
        <label className="governance-field">
          <span>Register type</span>
          <select name="type" value={type} disabled={isCorrection} onChange={(event) => setType(event.target.value as SacramentType)}>
            {SACRAMENT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
          </select>
        </label>
        <label className="governance-field">
          <span>Entry number (blank = auto)</span>
          <input name="entryNumber" maxLength={50} placeholder="Leave blank to generate" defaultValue="" />
        </label>
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={person}
            onChange={setPerson}
            label="Person *"
            placeholder="Search a member by name, member number or phone"
            required
            hint="The sacrament is recorded against the shared person record."
          />
        </div>
        <div className="registry-span-full">
          <MemberPicker
            accessToken={accessToken}
            value={relatedPerson}
            onChange={setRelatedPerson}
            label="Related person (e.g. bride, spouse)"
            placeholder="Search a member (optional)"
            excludePersonId={person?.personId}
          />
        </div>
        <label className="governance-field">
          <span>Event date *</span>
          <input name="eventDate" type="date" value={eventDate} onChange={(event) => setEventDate(event.target.value)} required />
        </label>
        <label className="governance-field">
          <span>Household</span>
          <select name="householdId" value={householdId} onChange={(event) => setHouseholdId(event.target.value)}>
            <option value="">Not linked to a household</option>
            {households.map((household) => (
              <option key={household.id} value={household.id}>{household.householdNumber} — {household.name}</option>
            ))}
          </select>
        </label>

        <div className="registry-form-section-heading registry-span-full" data-registry-section="1" tabIndex={-1}>
          <h3>Sacrament details</h3>
          <p>Location, officiating clergy and the fields specific to this register.</p>
        </div>
        <label className="governance-field">
          <span>Church or location</span>
          <input name="location" maxLength={300} defaultValue={source?.location ?? ''} placeholder="e.g. Demo Parish" />
        </label>
        <label className="governance-field">
          <span>Responsible clergy (officiant)</span>
          <input name="officiant" maxLength={200} defaultValue={source?.officiant ?? ''} placeholder="e.g. Father Tesfaye" />
        </label>
        <label className="governance-field">
          <span>Christian name (ስመ ክርስትና)</span>
          <input name="christianName" maxLength={200} defaultValue={source?.christianName ?? ''} />
        </label>
        <label className="governance-field">
          <span>Confessor name (የንስሐ አባት)</span>
          <input name="confessorName" maxLength={200} defaultValue={source?.confessorName ?? ''} />
        </label>
        <label className="governance-field">
          <span>Contact phone</span>
          <input name="contactPhone" type="tel" maxLength={50} defaultValue={source?.contactPhone ?? ''} />
        </label>
        <label className="governance-field">
          <span>Legacy serial (ተ.ቁ)</span>
          <input name="legacySerialNumber" maxLength={50} defaultValue={source?.legacySerialNumber ?? ''} />
        </label>

        {type === 'Baptism' ? (
          <>
            <label className="governance-field">
              <span>Birth date (የተወለዱበት ቀን)</span>
              <input name="birthDate" type="date" defaultValue={source?.baptismDetail?.birthDate ?? ''} />
            </label>
            <label className="governance-field">
              <span>Mother name (የእናት ስም)</span>
              <input name="motherName" maxLength={200} defaultValue={source?.baptismDetail?.motherName ?? ''} />
            </label>
            <label className="governance-field">
              <span>Birth certificate number</span>
              <input name="birthCertificateNumber" maxLength={100} defaultValue={source?.baptismDetail?.birthCertificateNumber ?? ''} />
            </label>
          </>
        ) : null}

        {type === 'AdultConvertBaptism' ? (
          <>
            <label className="governance-field">
              <span>Age at baptism (ዕድሜ)</span>
              <input name="ageAtBaptism" type="number" min={0} max={150} defaultValue={source?.convertBaptismDetail?.ageAtBaptism ?? ''} />
            </label>
            <label className="governance-field">
              <span>Previous denomination</span>
              <input name="previousDenomination" maxLength={200} defaultValue={source?.convertBaptismDetail?.previousDenomination ?? ''} />
            </label>
            <label className="governance-field">
              <span>City (ከተማ)</span>
              <input name="detailCity" maxLength={100} defaultValue={source?.convertBaptismDetail?.city ?? ''} />
            </label>
            <label className="governance-field">
              <span>Sub-city (ክ/ከተማ)</span>
              <input name="detailSubCity" maxLength={100} defaultValue={source?.convertBaptismDetail?.subCity ?? ''} />
            </label>
            <label className="governance-field">
              <span>Kebele (ቀበሌ)</span>
              <input name="detailKebele" maxLength={100} defaultValue={source?.convertBaptismDetail?.kebele ?? ''} />
            </label>
          </>
        ) : null}

        {type === 'Marriage' ? (
          <>
            <label className="governance-field">
              <span>Groom Christian name</span>
              <input name="groomChristianName" maxLength={200} defaultValue={source?.marriageDetail?.groomChristianName ?? ''} />
            </label>
            <label className="governance-field">
              <span>Bride Christian name</span>
              <input name="brideChristianName" maxLength={200} defaultValue={source?.marriageDetail?.brideChristianName ?? ''} />
            </label>
            <label className="governance-field">
              <span>Marriage certificate number</span>
              <input name="marriageCertificateNumber" maxLength={100} defaultValue={source?.marriageDetail?.marriageCertificateNumber ?? ''} />
            </label>
          </>
        ) : null}

        {type === 'Funeral' ? (
          <>
            <label className="governance-field">
              <span>Age at death (ዕድሜ)</span>
              <input name="ageAtDeath" type="number" min={0} max={150} defaultValue={source?.deathBurialDetail?.ageAtDeath ?? ''} />
            </label>
            <label className="governance-field">
              <span>Death date (የሞቱበት ቀን)</span>
              <input name="deathDate" type="date" defaultValue={source?.deathBurialDetail?.deathDate ?? ''} />
            </label>
            <label className="governance-field">
              <span>Burial date (የተቀበሩበት ቀን)</span>
              <input name="burialDate" type="date" defaultValue={source?.deathBurialDetail?.burialDate ?? ''} />
            </label>
            <label className="governance-field">
              <span>Cause of death</span>
              <input name="causeOfDeath" maxLength={500} defaultValue={source?.deathBurialDetail?.causeOfDeath ?? ''} />
            </label>
            <label className="governance-field">
              <span>Next of kin name</span>
              <input name="nextOfKinName" maxLength={200} defaultValue={source?.deathBurialDetail?.nextOfKinName ?? ''} />
            </label>
            <label className="governance-field">
              <span>Next of kin relationship</span>
              <input name="nextOfKinRelationship" maxLength={100} defaultValue={source?.deathBurialDetail?.nextOfKinRelationship ?? ''} />
            </label>
            <label className="governance-field">
              <span>Next of kin phone</span>
              <input name="nextOfKinPhone" type="tel" maxLength={50} defaultValue={source?.deathBurialDetail?.nextOfKinPhone ?? ''} />
            </label>
          </>
        ) : null}

        <div className="registry-form-section-heading registry-span-full" data-registry-section="2" tabIndex={-1}>
          <h3>Notes &amp; correction</h3>
          <p>{isCorrection ? 'Explain why the earlier entry is being corrected. Both entries stay in the register.' : 'Optional notes about this entry.'}</p>
        </div>
        {isCorrection ? (
          <label className="governance-field registry-span-full">
            <span>Correction reason *</span>
            <textarea name="correctionReason" className="registry-textarea" rows={2} maxLength={2000} required placeholder="e.g. The location was misspelled" />
          </label>
        ) : null}
        <label className="governance-field registry-span-full">
          <span>Notes</span>
          <textarea name="notes" className="registry-textarea" rows={2} maxLength={4000} defaultValue="" />
        </label>
        <div className="registry-actions-row registry-span-full">
          <button className="governance-primary" disabled={busy}>{busy ? 'Saving…' : isCorrection ? 'Save correction' : 'Save entry'}</button>
          <button className="governance-action" type="button" onClick={onClose} disabled={busy}>Cancel</button>
        </div>
      </form>
    </RegistryFloatingForm>
  );
}

function SacramentDetailDialog({ accessToken, entryId, canCreate, onClose, onCorrect }: {
  accessToken: string;
  entryId: string;
  canCreate: boolean;
  onClose: () => void;
  onCorrect: (entry: SacramentEntry) => void;
}) {
  const [currentId, setCurrentId] = useState(entryId);
  const [detail, setDetail] = useState<SacramentDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [revision, setRevision] = useState(0);

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<SacramentDetail>(`sacraments/${currentId}`, accessToken)
      .then((result) => { if (active) setDetail(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, currentId]);

  useEffect(() => load(), [load, revision]);

  const entry = detail?.entry;

  return (
    <ParishDialog
      title={entry ? sacramentLabel(entry.type) : 'Sacrament record'}
      eyebrow={entry ? `Register entry · ${entry.entryNumber}` : 'Sacrament register'}
      description={entry ? formatDualDate(entry.eventDate, entry.eventDateDual) : undefined}
      size="medium"
      onClose={onClose}
      error={error}
      footer={(
        <div className="pp-dialog-footer-actions">
          {canCreate && entry ? (
            <button type="button" className="governance-action" onClick={() => onCorrect(entry)}>Correct this record</button>
          ) : null}
          <button type="button" className="governance-primary" onClick={onClose}>Close record</button>
        </div>
      )}
    >
      {loading && !detail ? (
        <p className="pp-state" role="status">Loading the sacrament record…</p>
      ) : !detail || !entry ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error || 'This record could not be loaded.'}</p>
          <button type="button" className="governance-action" onClick={() => setRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : (
        <>
          <div className="pp-record-badges">
            <span className="pp-chip" data-status="Active">{sacramentShortLabel(entry.type)}</span>
            {entry.correctsEntryId ? <span className="pp-chip" data-status="Transferred">Correction entry</span> : null}
            {detail.corrections.length > 0 ? <span className="pp-chip" data-status="Inactive">Corrected {detail.corrections.length}×</span> : null}
          </div>
          <dl className="pp-detail-grid">
            <div className="pp-detail"><dt>Entry number</dt><dd>{entry.entryNumber}</dd></div>
            <div className="pp-detail"><dt>Person</dt><dd>{entry.personName ?? textOrDash(entry.personId)}</dd></div>
            <div className="pp-detail"><dt>Related person</dt><dd>{entry.relatedPersonName ?? '—'}</dd></div>
            <div className="pp-detail"><dt>Event date</dt><dd>{formatDualDate(entry.eventDate, entry.eventDateDual)}</dd></div>
            <div className="pp-detail"><dt>Church / location</dt><dd>{textOrDash(entry.location)}</dd></div>
            <div className="pp-detail"><dt>Officiant</dt><dd>{textOrDash(entry.officiant)}</dd></div>
            <div className="pp-detail"><dt>Christian name</dt><dd>{textOrDash(entry.christianName)}</dd></div>
            <div className="pp-detail"><dt>Confessor</dt><dd>{textOrDash(entry.confessorName)}</dd></div>
            <div className="pp-detail"><dt>Contact phone</dt><dd>{textOrDash(entry.contactPhone)}</dd></div>
            <div className="pp-detail"><dt>Legacy serial</dt><dd>{textOrDash(entry.legacySerialNumber)}</dd></div>
            <div className="pp-detail"><dt>Recorded</dt><dd>{formatDateTime(entry.createdAtUtc)}</dd></div>
            <div className="pp-detail"><dt>Notes</dt><dd>{textOrDash(entry.notes)}</dd></div>
          </dl>

          {entry.baptismDetail ? (
            <div className="pp-detail-block">
              <h3>Infant baptism details</h3>
              <dl className="pp-detail-grid">
                <div className="pp-detail"><dt>Birth date</dt><dd>{formatDate(entry.baptismDetail.birthDate)}</dd></div>
                <div className="pp-detail"><dt>Mother name</dt><dd>{textOrDash(entry.baptismDetail.motherName)}</dd></div>
                <div className="pp-detail"><dt>Birth certificate #</dt><dd>{textOrDash(entry.baptismDetail.birthCertificateNumber)}</dd></div>
              </dl>
            </div>
          ) : null}
          {entry.convertBaptismDetail ? (
            <div className="pp-detail-block">
              <h3>Convert baptism details</h3>
              <dl className="pp-detail-grid">
                <div className="pp-detail"><dt>Age at baptism</dt><dd>{entry.convertBaptismDetail.ageAtBaptism ?? '—'}</dd></div>
                <div className="pp-detail"><dt>Previous denomination</dt><dd>{textOrDash(entry.convertBaptismDetail.previousDenomination)}</dd></div>
                <div className="pp-detail"><dt>Address</dt><dd>{[entry.convertBaptismDetail.city, entry.convertBaptismDetail.subCity, entry.convertBaptismDetail.kebele].filter(Boolean).join(' / ') || '—'}</dd></div>
              </dl>
            </div>
          ) : null}
          {entry.marriageDetail ? (
            <div className="pp-detail-block">
              <h3>Marriage details</h3>
              <dl className="pp-detail-grid">
                <div className="pp-detail"><dt>Groom Christian name</dt><dd>{textOrDash(entry.marriageDetail.groomChristianName)}</dd></div>
                <div className="pp-detail"><dt>Bride Christian name</dt><dd>{textOrDash(entry.marriageDetail.brideChristianName)}</dd></div>
                <div className="pp-detail"><dt>Marriage certificate #</dt><dd>{textOrDash(entry.marriageDetail.marriageCertificateNumber)}</dd></div>
              </dl>
            </div>
          ) : null}
          {entry.deathBurialDetail ? (
            <div className="pp-detail-block">
              <h3>Death &amp; burial details</h3>
              <dl className="pp-detail-grid">
                <div className="pp-detail"><dt>Age at death</dt><dd>{entry.deathBurialDetail.ageAtDeath ?? '—'}</dd></div>
                <div className="pp-detail"><dt>Death date</dt><dd>{formatDate(entry.deathBurialDetail.deathDate)}</dd></div>
                <div className="pp-detail"><dt>Burial date</dt><dd>{formatDate(entry.deathBurialDetail.burialDate)}</dd></div>
                <div className="pp-detail"><dt>Cause of death</dt><dd>{textOrDash(entry.deathBurialDetail.causeOfDeath)}</dd></div>
                <div className="pp-detail"><dt>Next of kin</dt><dd>{textOrDash(entry.deathBurialDetail.nextOfKinName)}{entry.deathBurialDetail.nextOfKinRelationship ? ` (${entry.deathBurialDetail.nextOfKinRelationship})` : ''}</dd></div>
                <div className="pp-detail"><dt>Next of kin phone</dt><dd>{textOrDash(entry.deathBurialDetail.nextOfKinPhone)}</dd></div>
              </dl>
            </div>
          ) : null}

          {detail.originalEntry ? (
            <div className="pp-detail-block">
              <h3>Original entry</h3>
              <p className="pp-record-meta">
                This entry corrects <strong>{detail.originalEntry.entryNumber}</strong> ({formatDualDate(detail.originalEntry.eventDate, detail.originalEntry.eventDateDual)}).
              </p>
              <button type="button" className="governance-action" onClick={() => setCurrentId(detail.originalEntry!.id)}>View original record</button>
            </div>
          ) : null}

          {detail.corrections.length > 0 ? (
            <div className="pp-detail-block">
              <h3>Correction history</h3>
              <ol className="pp-history">
                {detail.corrections.map((correction) => (
                  <li key={correction.id}>
                    <span className="pp-history-dot" aria-hidden="true" />
                    <div>
                      <div className="pp-history-head">
                        <strong>{correction.entryNumber}</strong>
                        <time dateTime={correction.eventDate}>{formatDate(correction.eventDate)}</time>
                      </div>
                      <p>{correction.correctionReason || 'No correction reason recorded.'}</p>
                      <small>
                        {[correction.location, correction.officiant].filter(Boolean).join(' · ') || 'No location or officiant'}
                        {' · '}recorded {formatDateTime(correction.createdAtUtc)}
                      </small>
                      <button type="button" className="pp-link-button" onClick={() => setCurrentId(correction.id)}>View correction</button>
                    </div>
                  </li>
                ))}
              </ol>
            </div>
          ) : (
            <p className="registry-hint">No corrections have been recorded for this entry.</p>
          )}
        </>
      )}
    </ParishDialog>
  );
}

export function ParishSacraments({ accessToken, permissions, revision, onSaved }: Props) {
  const canCreate = permissions.includes('registry.sacraments:Create');
  const [entries, setEntries] = useState<SacramentEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState('all');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [localRevision, setLocalRevision] = useState(0);
  const [form, setForm] = useState<FormState>(null);
  const [detailId, setDetailId] = useState<string | null>(null);

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<SacramentEntry[]>('sacraments', accessToken)
      .then((rows) => { if (active) setEntries(rows); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  useEffect(() => load(), [load, revision, localRevision]);

  const correctedIds = useMemo(
    () => new Set(entries.filter((entry) => entry.correctsEntryId).map((entry) => entry.correctsEntryId as string)),
    [entries],
  );

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase();
    return entries.filter((entry) => {
      if (typeFilter !== 'all' && entry.type !== typeFilter) return false;
      if (fromDate && entry.eventDate < fromDate) return false;
      if (toDate && entry.eventDate > toDate) return false;
      if (!term) return true;
      return [entry.entryNumber, entry.personName, entry.relatedPersonName, entry.christianName, entry.confessorName, entry.location, entry.officiant]
        .some((value) => value && value.toLowerCase().includes(term));
    });
  }, [entries, search, typeFilter, fromDate, toDate]);

  const filtersActive = Boolean(search.trim()) || typeFilter !== 'all' || Boolean(fromDate) || Boolean(toDate);

  function handleSaved(notice: string) {
    setForm(null);
    onSaved(notice);
    setLocalRevision((value) => value + 1);
  }

  return (
    <div className="pp-section">
      <div className="pp-toolbar">
        <div className="pp-toolbar-main">
          <label className="pp-search">
            <span className="sr-only">Search sacrament records</span>
            <svg aria-hidden="true" viewBox="0 0 20 20" fill="none"><circle cx="9" cy="9" r="6"/><path d="m13.5 13.5 3.5 3.5"/></svg>
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Search entry number, person, location or officiant"
            />
          </label>
        </div>
        <div className="pp-toolbar-actions">
          {filtersActive ? (
            <button type="button" className="governance-action" onClick={() => { setSearch(''); setTypeFilter('all'); setFromDate(''); setToDate(''); }}>
              Clear filters
            </button>
          ) : null}
          {canCreate ? (
            <button type="button" className="governance-primary pp-primary-button" onClick={() => setForm({ entry: null })}>
              <span aria-hidden="true">+</span> Register sacrament record
            </button>
          ) : null}
        </div>
      </div>

      <div className="pp-filters" role="group" aria-label="Sacrament record filters">
        <label className="pp-filter">
          <span>Register type</span>
          <select value={typeFilter} onChange={(event) => setTypeFilter(event.target.value)}>
            <option value="all">All registers</option>
            {SACRAMENT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.short}</option>)}
          </select>
        </label>
        <label className="pp-filter">
          <span>Event date from</span>
          <input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} />
        </label>
        <label className="pp-filter">
          <span>Event date to</span>
          <input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} />
        </label>
      </div>

      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : null}

      <div className="governance-table-wrap">
        <table className="governance-table pp-table">
          <thead>
            <tr>
              <th scope="col">Entry #</th>
              <th scope="col">Register type</th>
              <th scope="col">Person</th>
              <th scope="col">Event date</th>
              <th scope="col">Record status</th>
              <th scope="col">Actions</th>
            </tr>
          </thead>
          <tbody>
            {loading && entries.length === 0 ? (
              <tr><td className="governance-empty" colSpan={6} role="status">Loading sacrament records…</td></tr>
            ) : null}
            {!loading && filtered.length === 0 ? (
              <tr>
                <td className="governance-empty" colSpan={6}>
                  {entries.length === 0
                    ? `No sacrament records yet.${canCreate ? ' Use “Register sacrament record” to add the first one.' : ''}`
                    : 'No sacrament records match these filters.'}
                </td>
              </tr>
            ) : null}
            {filtered.map((entry) => (
              <tr key={entry.id}>
                <td className="pp-mono">
                  <button type="button" className="pp-link-button" onClick={() => setDetailId(entry.id)}>{entry.entryNumber}</button>
                </td>
                <td>{sacramentShortLabel(entry.type)}</td>
                <td>{entry.personName ?? textOrDash(entry.personId)}</td>
                <td>{formatDualDate(entry.eventDate, entry.eventDateDual)}</td>
                <td>
                  {entry.correctsEntryId ? (
                    <span className="pp-chip" data-status="Transferred">Correction</span>
                  ) : correctedIds.has(entry.id) ? (
                    <span className="pp-chip" data-status="Inactive">Corrected</span>
                  ) : (
                    <span className="pp-chip" data-status="Active">Recorded</span>
                  )}
                </td>
                <td className="pp-actions-cell">
                  <RowMenu
                    label={`Actions for sacrament entry ${entry.entryNumber}`}
                    items={[
                      { label: 'View details & corrections', onClick: () => setDetailId(entry.id) },
                      ...(canCreate ? [{ label: 'Correct record (append-only)', onClick: () => setForm({ entry }) }] : []),
                    ]}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {filtered.length > 0 ? (
        <p className="governance-muted pp-result-count">
          Showing {filtered.length} of {entries.length} register entr{entries.length === 1 ? 'y' : 'ies'}
        </p>
      ) : null}

      {form ? (
        <SacramentFormDialog
          accessToken={accessToken}
          source={form.entry}
          onClose={() => setForm(null)}
          onSaved={handleSaved}
        />
      ) : null}

      {detailId ? (
        <SacramentDetailDialog
          accessToken={accessToken}
          entryId={detailId}
          canCreate={canCreate}
          onClose={() => setDetailId(null)}
          onCorrect={(entry) => { setDetailId(null); setForm({ entry }); }}
        />
      ) : null}
    </div>
  );
}
