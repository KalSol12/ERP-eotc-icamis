import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData, getOrganizationData, saveBusinessData } from '../api';

type Row = { id: string; [key: string]: unknown };
const approvalModeValues: Record<string, number> = { AnyOne: 0, AllOf: 1, Majority: 2 };

export function WorkflowWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const [definitions, setDefinitions] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [stages, setStages] = useState<Row[]>([]);
  const [stageEditing, setStageEditing] = useState<Row | null>(null);
  const [stagesLoading, setStagesLoading] = useState(false);
  const [selected, setSelected] = useState<Row | null>(null);
  const [editing, setEditing] = useState<Row | 'new' | null>(null);
  const [revision, setRevision] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    void getBusinessData<Row[]>('workflow/definitions', accessToken).then((data) => { if (active) setDefinitions(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (permissions.includes('org.units:View')) {
      void getOrganizationData<Row[]>('units', accessToken).then((data) => { if (active) setUnits(data); }).catch(() => {});
    }
    return () => { active = false; };
  }, [accessToken, permissions, revision]);
  useEffect(() => {
    if (!selected || !permissions.includes('workflow.stages:View')) return;
    let active = true;
    setStages([]);
    setStagesLoading(true);
    void getBusinessData<Row[]>(`workflow/definitions/${selected.id}/stages`, accessToken)
      .then((data) => { if (active) setStages(data); }).catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setStagesLoading(false); });
    return () => { active = false; };
  }, [selected, accessToken, permissions, revision]);
  const current = editing && editing !== 'new' ? editing : null;
  const initial = (key: string) => String(current?.[key] ?? '');
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    const body: Record<string, unknown> = { name: value('name'), nameAm: value('nameAm') || null, description: value('description') || null };
    if (current) body.isActive = form.has('isActive');
    else Object.assign(body, { code: value('code'), domain: value('domain'), organizationUnitId: value('organizationUnitId') || null });
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`workflow/definitions${current ? `/${current.id}` : ''}`, current ? 'PUT' : 'POST', body, accessToken);
      setEditing(null); setSelected(null); setNotice('Definition saved.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save.'); }
    finally { setBusy(false); }
  }
  async function saveStage(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!stageEditing || busy) return;
    const form = new FormData(event.currentTarget);
    const name = String(form.get('name') ?? '').trim();
    const nameAm = String(form.get('nameAm') ?? '').trim();
    if (!name) { setError('Enter a stage name.'); return; }
    const mode = typeof stageEditing.approvalMode === 'number'
      ? stageEditing.approvalMode : approvalModeValues[String(stageEditing.approvalMode)];
    if (mode === undefined) { setError('Unable to preserve the existing stage settings. Reload and try again.'); return; }
    setBusy(true); setError(''); setNotice('');
    try {
      // Preserve the stage's existing settings when updating its display names.
      await saveBusinessData(`workflow/stages/${stageEditing.id}`, 'PUT', {
        name, nameAm: nameAm || null,
        approvalMode: mode, isFinal: stageEditing.isFinal,
        allowSelfApproval: stageEditing.allowSelfApproval,
        requireCommentOnReject: stageEditing.requireCommentOnReject,
        minAmount: stageEditing.minAmount ?? null, maxAmount: stageEditing.maxAmount ?? null,
        isActive: stageEditing.isActive,
      }, accessToken);
      setStageEditing(null); setNotice('Stage name saved.'); setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save stage.'); }
    finally { setBusy(false); }
  }
  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Workflow</p><h2>Definitions</h2></div></div>
    {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
    {notice && <p className="governance-feedback" role="status">{notice}</p>}
    {permissions.includes('workflow.definitions:Create') && <button className="governance-primary" onClick={() => setEditing('new')}>Add definition</button>}
    {editing && <WorkspaceFormDialog title={current ? "Edit definition" : "Add definition"} section="Definitions" brand="Workflow" busy={busy} error={error} onClose={() => setEditing(null)}><form key={current?.id ?? 'new'} className="governance-form" onSubmit={(e) => void save(e)}>
      <h3>{current ? 'Edit' : 'Add'} definition</h3>
      {(current ? [['name', 'Name'], ['nameAm', 'Name (Amharic)'], ['description', 'Description']]
        : [['code', 'Code'], ['name', 'Name'], ['nameAm', 'Name (Amharic)'], ['domain', 'Domain'], ['description', 'Description']])
        .map(([key, label]) => <label key={key} className="governance-field"><span>{label}</span>
          <input name={key} defaultValue={initial(key)} required={['code', 'name', 'domain'].includes(key)} /></label>)}
      {current ? <label className="governance-field"><span>Active</span><input name="isActive" type="checkbox" defaultChecked={Boolean(current.isActive)} /></label>
        : <label className="governance-field"><span>Organization unit</span>{units.length ? <select name="organizationUnitId" defaultValue="">
          <option value="">None</option>{units.map((u) => <option key={u.id} value={u.id}>{String(u.name)}</option>)}</select>
          : <input name="organizationUnitId" placeholder="Optional unit ID" />}</label>}
      <button className="governance-primary" disabled={busy}>Save</button>
      <button type="button" className="governance-action" onClick={() => setEditing(null)}>Cancel</button>
    </form></WorkspaceFormDialog>}
    <RecordTable><table className="governance-table">
      <thead><tr><th>Code</th><th>Name</th><th>Domain</th><th>Active</th><th>Actions</th></tr></thead>
      <tbody>{definitions.map((d) => <tr key={d.id}><td>{String(d.code)}</td><td>{String(d.name)}</td><td>{String(d.domain)}</td>
        <td>{d.isActive ? 'Yes' : 'No'}</td><td>
          {permissions.includes('workflow.definitions:Edit') && <button className="governance-action" onClick={() => setEditing(d)}>Edit</button>}
          {permissions.includes('workflow.stages:View') && <button className="governance-action" onClick={() => { setStageEditing(null); setSelected(d); }}>View stages</button>}
        </td></tr>)}</tbody>
    </table></RecordTable>
    {selected && <div className="governance-form"><h3>Stages · {String(selected.name)}</h3>
      {stagesLoading && <p role="status">Loading stages…</p>}
      {!stagesLoading && stages.map((s) => <p key={s.id}>{String(s.sequence)} · {String(s.name)} {s.isFinal ? '· Final' : ''}
        {permissions.includes('workflow.stages:Edit') && <button className="governance-action" onClick={() => setStageEditing(s)}>Edit name</button>}</p>)}
      {!stagesLoading && !stages.length && <p>No stages listed.</p>}
      {stageEditing && <WorkspaceFormDialog title="Edit stage name" section="Stages" brand="Workflow" busy={busy} error={error} onClose={() => setStageEditing(null)}><form className="governance-form" key={stageEditing.id} onSubmit={(e) => void saveStage(e)}>
        <label className="governance-field"><span>Stage name</span><input name="name" required defaultValue={String(stageEditing.name ?? '')} /></label>
        <label className="governance-field"><span>Name (Amharic)</span><input name="nameAm" defaultValue={String(stageEditing.nameAm ?? '')} /></label>
        <button className="governance-primary" disabled={busy}>Save name</button>
        <button type="button" className="governance-action" disabled={busy} onClick={() => setStageEditing(null)}>Cancel</button>
      </form></WorkspaceFormDialog>}
      <button className="governance-action" onClick={() => { setSelected(null); setStageEditing(null); }}>Close</button>
    </div>}
  </div>;
}
