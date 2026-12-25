import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData, postBusinessResult, saveBusinessData } from '../api';

type Row = { id: string; [key: string]: unknown };
type Section = 'fiscal-periods' | 'number-sequences';
const pages: Record<Section, string> = { 'fiscal-periods': 'platform.fiscalperiods', 'number-sequences': 'platform.numbersequences' };
const labels: Record<Section, string> = { 'fiscal-periods': 'Fiscal periods', 'number-sequences': 'Number sequences' };
const nextStates: Record<string, string[]> = { Open: ['Closing'], Closing: ['Open', 'Locked'], Locked: ['Closed'], Closed: [] };

export function PlatformWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const available = (Object.keys(pages) as Section[]).filter((s) => permissions.includes(`${pages[s]}:View`));
  const [section, setSection] = useState<Section>('fiscal-periods');
  const selected = available.includes(section) ? section : available[0];
  const [rows, setRows] = useState<Row[]>([]);
  const [periods, setPeriods] = useState<Row[]>([]);
  const [editing, setEditing] = useState<Row | 'new' | null>(null);
  const [revision, setRevision] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    if (!selected) return;
    let active = true;
    setError(''); setRows([]);
    void getBusinessData<Row[]>(`platform/${selected}`, accessToken).then((data) => { if (active) setRows(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (selected === 'number-sequences' && permissions.includes('platform.fiscalperiods:View')) {
      void getBusinessData<Row[]>('platform/fiscal-periods', accessToken).then((data) => { if (active) setPeriods(data); }).catch(() => {});
    }
    return () => { active = false; };
  }, [selected, accessToken, permissions, revision]);
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    setBusy(true); setError(''); setNotice('');
    try {
      if (selected === 'fiscal-periods') {
        await saveBusinessData('platform/fiscal-periods', 'POST', { name: value('name'), fiscalYear: value('fiscalYear'), startDate: value('startDate'), endDate: value('endDate') }, accessToken);
      } else {
        await saveBusinessData(`platform/number-sequences/${encodeURIComponent(value('documentType'))}`, 'PUT', {
          fiscalPeriodId: value('fiscalPeriodId'), prefix: value('prefix'), padding: Number(value('padding')), startValue: Number(value('startValue') || 1),
        }, accessToken);
      }
      setEditing(null); setNotice('Record saved.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save.'); }
    finally { setBusy(false); }
  }
  async function action(path: string, body: object | null, message: string) {
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`platform/${path}`, 'POST', body, accessToken);
      setNotice(message); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Action failed.'); }
    finally { setBusy(false); }
  }
  async function reserve(row: Row) {
    if (!window.confirm('Reserve the next number? This consumes a number.')) return;
    setBusy(true); setError(''); setNotice('');
    try {
      const result = await postBusinessResult<{ number: string | number }>(
        `platform/number-sequences/${encodeURIComponent(String(row.documentType))}/next?fiscalPeriodId=${encodeURIComponent(String(row.fiscalPeriodId))}`, null, accessToken);
      setNotice(`Reserved number: ${result.number}`); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to reserve number.'); }
    finally { setBusy(false); }
  }
  if (!selected) return <p>No Platform pages are available.</p>;
  const canEdit = permissions.includes(`${pages[selected]}:Edit`);
  const current = editing && editing !== 'new' ? editing : null;
  const initial = (key: string) => String(current?.[key] ?? '');
  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Platform</p><h2>{labels[selected]}</h2></div></div>
    <nav className="governance-tabs">{available.map((s) => <button key={s} className={s === selected ? 'governance-tab is-active' : 'governance-tab'}
      onClick={() => { setSection(s); setEditing(null); setNotice(''); }}>{labels[s]}</button>)}</nav>
    {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
    {notice && <p className="governance-feedback" role="status">{notice}</p>}
    {((selected === 'fiscal-periods' && permissions.includes('platform.fiscalperiods:Create')) || (selected === 'number-sequences' && canEdit)) &&
      <button className="governance-primary" onClick={() => setEditing('new')}>{selected === 'fiscal-periods' ? 'Add fiscal period' : 'Configure sequence'}</button>}
    {editing && <WorkspaceFormDialog title={current ? "Edit record" : selected === "fiscal-periods" ? "Add fiscal period" : "Configure number sequence"} section={labels[selected]} brand="Platform" busy={busy} error={error} onClose={() => setEditing(null)}><form key={current?.id ?? 'new'} className="governance-form" onSubmit={(e) => void save(e)}>
      <h3>{selected === 'fiscal-periods' ? 'Fiscal period' : 'Number sequence'}</h3>
      {(selected === 'fiscal-periods' ? [['name', 'Name', 'text'], ['fiscalYear', 'Fiscal year', 'text'], ['startDate', 'Start date', 'date'], ['endDate', 'End date', 'date']]
        : [['documentType', 'Document type', 'text'], ['prefix', 'Prefix', 'text'], ['padding', 'Padding', 'number'], ['startValue', 'Start value', 'number']]).map(([name, label, type]) =>
        <label key={name} className="governance-field"><span>{label}</span><input name={name} type={type} required
          min={type === 'number' ? 1 : undefined} readOnly={name === 'documentType' && Boolean(current)}
          defaultValue={initial(name) || (name === 'startValue' || name === 'padding' ? '1' : '')} /></label>)}
      {selected === 'number-sequences' && <label className="governance-field"><span>Fiscal period</span>
        {periods.length ? <select name="fiscalPeriodId" defaultValue={initial('fiscalPeriodId')} required><option value="">Select period</option>
          {periods.map((p) => <option key={p.id} value={p.id}>{String(p.name)}</option>)}</select>
          : <input name="fiscalPeriodId" defaultValue={initial('fiscalPeriodId')} placeholder="Period ID" required />}</label>}
      <button className="governance-primary" disabled={busy}>Save</button>
      <button type="button" className="governance-action" onClick={() => setEditing(null)}>Cancel</button>
    </form></WorkspaceFormDialog>}
    <div className="governance-table-wrap"><table className="governance-table">
      <thead><tr>{(selected === 'fiscal-periods' ? ['Name', 'Year', 'Start', 'End', 'State'] : ['Document type', 'Prefix', 'Next value', 'Padding']).map((h) => <th key={h}>{h}</th>)}<th>Actions</th></tr></thead>
      <tbody>{rows.map((row) => <tr key={row.id}>
        {(selected === 'fiscal-periods' ? ['name', 'fiscalYear', 'startDate', 'endDate', 'state'] : ['documentType', 'prefix', 'nextValue', 'padding'])
          .map((key) => <td key={key}>{String(row[key] ?? '—')}</td>)}
        <td>{selected === 'fiscal-periods' ? <>
          {canEdit && (nextStates[String(row.state)] ?? []).map((state) => <button key={state} className="governance-action" disabled={busy}
            onClick={() => { if (window.confirm(`Change period to ${state}?`)) void action(`fiscal-periods/${row.id}/state`, { state }, 'Period updated.'); }}>{state}</button>)}
          {permissions.includes('platform.fiscalperiods:Approve') && ['Locked', 'Closed'].includes(String(row.state)) &&
            <button className="governance-action" disabled={busy} onClick={() => { if (window.confirm('Reopen this period?')) void action(`fiscal-periods/${row.id}/reopen`, null, 'Period reopened.'); }}>Reopen</button>}
        </> : <>{canEdit && <><button className="governance-action" onClick={() => setEditing(row)}>Configure</button>
          <button className="governance-action" disabled={busy} onClick={() => void reserve(row)}>Reserve next</button></>}</>}</td>
      </tr>)}</tbody>
    </table></div>
  </div>;
}
