import { useState, type ChangeEvent, type FormEvent } from 'react';
import {
  inspectParishWorkbook,
  saveParishResult,
  uploadParishWorkbook,
  type ParishImportResult,
  type WorkbookSheetSummary,
} from '../api';

type Props = {
  accessToken: string;
  permissions: string[];
  onCommitted: () => void;
};

type RegisterType = 'members' | 'infant-baptisms' | 'convert-baptisms' | 'marriages' | 'deaths';
type InputMode = 'xlsx' | 'json';

const REGISTER_OPTIONS: { id: RegisterType; label: string; page: string; sample: object[] }[] = [
  {
    id: 'members',
    label: 'Members (የምዕመናን መመዝገብ)',
    page: 'registry.memberships',
    sample: [
      {
        serialNumber: '1',
        fullName: 'አበበ ከበደ ታደሰ',
        gender: 'ወንድ',
        christianName: 'ወልደ ጊዮርጊስ',
        dateOfBirth: { ethiopian: { year: 1985, month: 4, day: 12 } },
        maritalStatus: 'ያገባ',
        familySize: 4,
        confessorName: 'መልአከ ገነት ገብረ ማርያም',
        memberNumber: 'PM-LEGACY-001',
        educationLevel: 'Degree',
        fieldOfStudy: 'Engineering',
        occupation: 'Engineer',
        city: 'Addis Ababa',
        subCity: 'Bole',
        kebele: '03',
        phone: '0911000000',
        secondaryPhone: '0922000000',
      },
    ],
  },
  {
    id: 'infant-baptisms',
    label: 'Infant Baptisms (የልደት/ክርስትና መዝገብ)',
    page: 'registry.sacraments',
    sample: [
      {
        serialNumber: '1',
        childFullName: 'ዳዊት አበበ ከበደ',
        gender: 'ወንድ',
        birthDate: { ethiopian: { year: 2018, month: 1, day: 5 } },
        baptismDate: { ethiopian: { year: 2018, month: 2, day: 15 } },
        motherName: 'ትዕግስት ኃይሉ',
        confessorName: 'መልአከ ገነት ገብረ ማርያም',
        christianName: 'ወልደ ሚካኤል',
        birthCertificateNumber: 'BC-2018-001',
        phone: '0911000000',
      },
    ],
  },
  {
    id: 'convert-baptisms',
    label: 'Convert Baptisms (የአዳዲስ ተጠማቂያን መዝገብ)',
    page: 'registry.sacraments',
    sample: [
      {
        serialNumber: '1',
        fullName: 'ሳራ ዮሐንስ',
        gender: 'ሴት',
        age: 26,
        previousDenomination: 'Protestant',
        confessorName: 'መልአከ ገነት ገብረ ማርያም',
        baptismDate: { ethiopian: { year: 2018, month: 3, day: 10 } },
        christianName: 'ወለተ ማርያም',
        city: 'Addis Ababa',
        subCity: 'Yeka',
        kebele: '08',
        phone: '0911223344',
      },
    ],
  },
  {
    id: 'marriages',
    label: 'Marriages (የጋብቻ መዝገብ)',
    page: 'registry.sacraments',
    sample: [
      {
        serialNumber: '1',
        groomName: 'ዮሴፍ ተስፋዬ',
        groomChristianName: 'ተክለ ሃይማኖት',
        brideName: 'ማርታ አለሙ',
        brideChristianName: 'ወለተ ኪዳን',
        marriageDate: { ethiopian: { year: 2018, month: 5, day: 20 } },
        confessorName: 'መልአከ ገነት ገብረ ማርያም',
        marriageCertificateNumber: 'MC-2018-001',
        phone: '0911556677',
      },
    ],
  },
  {
    id: 'deaths',
    label: 'Deaths & Burials (የሙታን መዝገብ)',
    page: 'registry.sacraments',
    sample: [
      {
        serialNumber: '1',
        fullName: 'በቀለ ገብረ ሕይወት',
        gender: 'ወንድ',
        christianName: 'ገብረ ጊዮርጊስ',
        age: 74,
        deathOrBurialDate: { ethiopian: { year: 2018, month: 4, day: 2 } },
        burialDate: { ethiopian: { year: 2018, month: 4, day: 3 } },
        causeOfDeath: 'Natural causes',
        confessorName: 'መልአከ ገነት ገብረ ማርያም',
        nextOfKinName: 'ሰላማዊት በቀለ',
        nextOfKinRelationship: 'Daughter',
        nextOfKinPhone: '0911889900',
      },
    ],
  },
];

export function ParishRegistryImportPanel({ accessToken, permissions, onCommitted }: Props) {
  const allowed = REGISTER_OPTIONS.filter((opt) => permissions.includes(`${opt.page}:Import`));
  const [inputMode, setInputMode] = useState<InputMode>('xlsx');
  const [registerType, setRegisterType] = useState<RegisterType>(allowed[0]?.id ?? 'members');
  const [calendar, setCalendar] = useState<'ethiopian' | 'gregorian'>('ethiopian');
  const [file, setFile] = useState<File | null>(null);
  const [sheets, setSheets] = useState<WorkbookSheetSummary[]>([]);
  const [selectedSheet, setSelectedSheet] = useState('');
  const [sourceFileName, setSourceFileName] = useState('');
  const [payload, setPayload] = useState('');
  const [result, setResult] = useState<ParishImportResult | null>(null);
  const [cleanDryRunKey, setCleanDryRunKey] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  if (!allowed.length) {
    return <p className="governance-muted">You do not have import permission for any parish register.</p>;
  }

  const active = allowed.find((opt) => opt.id === registerType) ?? allowed[0];
  const currentKey =
    inputMode === 'xlsx'
      ? `xlsx:${active.id}:${file?.name ?? ''}:${file?.size ?? 0}:${selectedSheet}:${calendar}`
      : `json:${active.id}:${payload}`;

  async function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const picked = event.target.files?.[0] ?? null;
    setFile(picked);
    setSheets([]);
    setSelectedSheet('');
    setResult(null);
    setCleanDryRunKey(null);
    setError('');
    if (!picked) return;

    setBusy(true);
    try {
      const inspection = await inspectParishWorkbook(picked, accessToken);
      setSheets(inspection.sheets);
      const preferred =
        inspection.sheets.find((s) => s.detectedRegisterType === active.id)
        ?? inspection.sheets.find((s) => s.detectedRegisterType && allowed.some((a) => a.id === s.detectedRegisterType))
        ?? inspection.sheets[0];
      if (preferred) {
        setSelectedSheet(preferred.sheetName);
        if (preferred.detectedRegisterType && allowed.some((a) => a.id === preferred.detectedRegisterType)) {
          setRegisterType(preferred.detectedRegisterType as RegisterType);
        }
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to inspect workbook.');
    } finally {
      setBusy(false);
    }
  }

  function handleSheetChange(sheetName: string) {
    setSelectedSheet(sheetName);
    setResult(null);
    setCleanDryRunKey(null);
    setError('');
    const info = sheets.find((s) => s.sheetName === sheetName);
    if (info?.detectedRegisterType && allowed.some((a) => a.id === info.detectedRegisterType)) {
      setRegisterType(info.detectedRegisterType as RegisterType);
    }
  }

  function loadSample() {
    setPayload(JSON.stringify(active.sample, null, 2));
    setResult(null);
    setCleanDryRunKey(null);
    setError('');
  }

  async function runImport(dryRun: boolean) {
    setError('');

    if (inputMode === 'xlsx') {
      if (!file) {
        setError('Select an .xlsx workbook first.');
        return;
      }
      setBusy(true);
      try {
        const response = await uploadParishWorkbook(
          active.id,
          file,
          { dryRun, calendar, sheetName: selectedSheet || null },
          accessToken,
        );
        setResult(response);
        if (dryRun && response.errorCount === 0) {
          setCleanDryRunKey(currentKey);
        } else if (!dryRun) {
          setCleanDryRunKey(null);
          onCommitted();
        }
      } catch (e) {
        setError(e instanceof Error ? e.message : 'Import failed.');
        setCleanDryRunKey(null);
      } finally {
        setBusy(false);
      }
      return;
    }

    let rows: unknown;
    try {
      rows = JSON.parse(payload);
    } catch {
      setError('Rows JSON is invalid. Check syntax or click "Load sample".');
      return;
    }
    if (!Array.isArray(rows) || rows.length === 0) {
      setError('Provide a non-empty JSON array of register rows.');
      return;
    }

    setBusy(true);
    try {
      const response = await saveParishResult<ParishImportResult>(
        `imports/${active.id}?dryRun=${dryRun ? 'true' : 'false'}`,
        'POST',
        { sourceFileName: sourceFileName.trim() || null, rows },
        accessToken,
      );
      setResult(response);
      if (dryRun && response.errorCount === 0) {
        setCleanDryRunKey(currentKey);
      } else if (!dryRun) {
        setCleanDryRunKey(null);
        onCommitted();
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Import failed.');
      setCleanDryRunKey(null);
    } finally {
      setBusy(false);
    }
  }

  const canCommit = cleanDryRunKey === currentKey && !busy;

  return (
    <div className="governance-workspace">
      <div className="governance-tabs" role="tablist" aria-label="Import input format">
        <button
          type="button"
          className={inputMode === 'xlsx' ? 'governance-tab is-active' : 'governance-tab'}
          onClick={() => { setInputMode('xlsx'); setResult(null); setCleanDryRunKey(null); setError(''); }}
        >
          Excel (.xlsx) Upload
        </button>
        <button
          type="button"
          className={inputMode === 'json' ? 'governance-tab is-active' : 'governance-tab'}
          onClick={() => { setInputMode('json'); setResult(null); setCleanDryRunKey(null); setError(''); }}
        >
          JSON Rows
        </button>
      </div>

      <form
        className="governance-form"
        onSubmit={(e: FormEvent) => {
          e.preventDefault();
          void runImport(true);
        }}
      >
        <h3>{inputMode === 'xlsx' ? 'Upload EOTC Parish Registry workbook (.xlsx)' : 'Dry-run & atomic JSON import'}</h3>

        {inputMode === 'xlsx' ? (
          <>
            <label className="governance-field">
              <span>Excel workbook (.xlsx, max 10 MB)</span>
              <input type="file" accept=".xlsx" onChange={(e) => void handleFileChange(e)} />
            </label>
            <label className="governance-field">
              <span>Worksheet</span>
              <select value={selectedSheet} onChange={(e) => handleSheetChange(e.target.value)} disabled={!sheets.length}>
                <option value="">{sheets.length ? 'Select worksheet' : 'Upload a workbook to inspect sheets'}</option>
                {sheets.map((s) => (
                  <option key={s.sheetName} value={s.sheetName}>
                    {s.sheetName} ({s.dataRowCount} rows{s.detectedRegisterType ? ` · ${s.detectedRegisterType}` : ''})
                  </option>
                ))}
              </select>
            </label>
            <label className="governance-field">
              <span>Text date calendar</span>
              <select
                value={calendar}
                onChange={(e) => {
                  setCalendar(e.target.value as 'ethiopian' | 'gregorian');
                  setCleanDryRunKey(null);
                }}
              >
                <option value="ethiopian">Ethiopian (ዓ.ም / D/M/YYYY)</option>
                <option value="gregorian">Gregorian (YYYY-MM-DD / D/M/YYYY)</option>
              </select>
            </label>
          </>
        ) : (
          <label className="governance-field">
            <span>Source file name (audit)</span>
            <input
              type="text"
              placeholder="e.g. parish-registers-2018.xlsx"
              value={sourceFileName}
              onChange={(e) => setSourceFileName(e.target.value)}
            />
          </label>
        )}

        <label className="governance-field">
          <span>Register template</span>
          <select
            value={active.id}
            onChange={(e) => {
              setRegisterType(e.target.value as RegisterType);
              setResult(null);
              setCleanDryRunKey(null);
              setError('');
            }}
          >
            {allowed.map((opt) => (
              <option key={opt.id} value={opt.id}>{opt.label}</option>
            ))}
          </select>
        </label>

        <div className="registry-span-full registry-actions-row">
          {inputMode === 'json' && (
            <button type="button" className="governance-action" onClick={loadSample}>Load sample</button>
          )}
          <button type="submit" className="governance-primary" disabled={busy}>Run dry-run validation</button>
          <button type="button" className="governance-action" disabled={!canCommit} onClick={() => void runImport(false)}>
            Commit import
          </button>
        </div>

        {inputMode === 'json' && (
          <label className="governance-field registry-span-full">
            <span>Rows JSON array (accepts Gregorian or Ethiopian dates)</span>
            <textarea
              className="registry-textarea"
              rows={12}
              value={payload}
              onChange={(e) => {
                setPayload(e.target.value);
                setCleanDryRunKey(null);
              }}
              placeholder='Click "Load sample" to see the exact template fields for this register.'
            />
          </label>
        )}

        <p className="governance-muted registry-span-full registry-note">
          Commit stays disabled until a dry run succeeds with 0 errors. Blank numbered template rows (1–19 with only ተ.ቁ) are skipped automatically. Annual dues (ዓመታዊ ክፍያ) and fingerprint biometrics (የጣት አሻራ) are logged as warnings and not imported.
        </p>
      </form>

      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}

      {result && (
        <div className="governance-form">
          <h3>{result.dryRun ? 'Dry-run report' : 'Import committed'}</h3>
          <div className="registry-summary-grid registry-span-full">
            <div><span className="registry-stat-label">Total</span><strong>{result.totalRows}</strong></div>
            <div><span className="registry-stat-label">Valid</span><strong>{result.validRows}</strong></div>
            <div><span className="registry-stat-label">Errors</span><strong>{result.errorCount}</strong></div>
            <div><span className="registry-stat-label">Created</span><strong>{result.createdCount}</strong></div>
            <div><span className="registry-stat-label">Duplicates skipped</span><strong>{result.skippedDuplicateCount}</strong></div>
          </div>

          {result.errors.length > 0 && (
            <div className="governance-table-wrap registry-span-full">
              <table className="governance-table">
                <thead><tr><th>Row</th><th>Column</th><th>Code</th><th>Error</th></tr></thead>
                <tbody>
                  {result.errors.map((err, i) => (
                    <tr key={`${err.rowNumber}-${err.column}-${i}`}>
                      <td>{err.rowNumber}</td><td>{err.column}</td><td>{err.code}</td><td>{err.message}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          {result.warnings.length > 0 && (
            <div className="governance-table-wrap registry-span-full">
              <table className="governance-table">
                <thead><tr><th>Row</th><th>Column</th><th>Code</th><th>Warning</th></tr></thead>
                <tbody>
                  {result.warnings.map((warn, i) => (
                    <tr key={`${warn.rowNumber}-${warn.column}-${i}`}>
                      <td>{warn.rowNumber}</td><td>{warn.column}</td><td>{warn.code}</td><td>{warn.message}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
