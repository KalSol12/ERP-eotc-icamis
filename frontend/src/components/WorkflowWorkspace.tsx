import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData, getOrganizationData, saveBusinessData } from '../api';

type Row = { id: string; [key: string]: unknown };
const approvalModeValues: Record<string, number> = { AnyOne: 0, AllOf: 1, Majority: 2 };
const instanceStatusLabels: Record<number, string> = { 0: 'Running', 1: 'Approved', 2: 'Rejected', 3: 'Cancelled' };
const decisions: Record<string, number> = { Approve: 1, Reject: 2 };

export function WorkflowWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const [definitions, setDefinitions] = useState<Row[]>([]);
  const [units, setUnits] = useState<Row[]>([]);
  const [stages, setStages] = useState<Row[]>([]);
  const [stageEditing, setStageEditing] = useState<Row | null>(null);
  const [stagesLoading, setStagesLoading] = useState(false);
  const [selected, setSelected] = useState<Row | null>(null);
  const [editing, setEditing] = useState<Row | 'new' | null>(null);
  const [instances, setInstances] = useState<Row[]>([]);
  const [instanceStatus, setInstanceStatus] = useState(0);
  const [decision, setDecision] = useState<{ instance: Row; decision: 'Approve' | 'Reject' } | null>(null);
  const [matrix, setMatrix] = useState<Row[]>([]);
  const [matrixEditing, setMatrixEditing] = useState(false);
  const [revision, setRevision] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);

  const canViewInstances = permissions.includes('workflow.instances:View');
  const canApprove = permissions.includes('workflow.instances:Approve');
  const canViewMatrix = permissions.includes('workflow.approvalmatrix:View');
  const canCreateMatrix = permissions.includes('workflow.approvalmatrix:Create');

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
    if (!canViewInstances) return;
    let active = true;
    void getBusinessData<Row[]>(`workflow/instances?status=${instanceStatus}`, accessToken)
      .then((data) => { if (active) setInstances(data); }).catch((e: Error) => { if (active) setError(e.message); });
    return () => { active = false; };
  }, [accessToken, canViewInstances, instanceStatus, revision]);

  useEffect(() => {
    if (!canViewMatrix) return;
    let active = true;
    void getBusinessData<Row[]>('workflow/approval-matrix', accessToken)
      .then((data) => { if (active) setMatrix(data); }).catch((e: Error) => { if (active) setError(e.message); });
    return () => { active = false; };
  }, [accessToken, canViewMatrix, revision]);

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

  function refresh(message: string) {
    setNotice(message);
    setRevision((n) => n + 1);
  }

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
      setEditing(null); setSelected(null);
      refresh('Definition saved.');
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
      setStageEditing(null);
      refresh('Stage name saved.');
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save stage.'); }
    finally { setBusy(false); }
  }

  async function decide(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!decision || busy) return;
    const form = new FormData(event.currentTarget);
    const comment = String(form.get('comment') ?? '').trim();
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`workflow/instances/${decision.instance.id}/decide`, 'POST', {
        decision: decisions[decision.decision], comment: comment || null,
      }, accessToken);
      const label = decision.decision === 'Approve' ? 'approved' : 'rejected';
      setDecision(null);
      refresh(`Workflow ${label}.`);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to record the decision.'); }
    finally { setBusy(false); }
  }

  async function saveMatrix(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const form = new FormData(event.currentTarget);
    const value = (key: string) => String(form.get(key) ?? '').trim();
    const numeric = (key: string) => { const raw = value(key); return raw ? Number(raw) : null; };
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData('workflow/approval-matrix', 'POST', {
        domain: value('domain'),
        organizationUnitId: value('organizationUnitId') || null,
        stageSequence: Number(value('stageSequence') || '1'),
        minAmount: numeric('minAmount'), maxAmount: numeric('maxAmount'),
        eligibleRoleCode: value('eligibleRoleCode') || null,
        eligiblePositionCode: value('eligiblePositionCode') || null,
        eligiblePermissionCode: value('eligiblePermissionCode') || null,
        priority: Number(value('priority') || '0'),
      }, accessToken);
      setMatrixEditing(false);
      refresh('Approval rule saved.');
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save the approval rule.'); }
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

    {canViewInstances && <div className="governance-heading"><div><p className="workspace-eyebrow">Workflow</p><h2>Approvals</h2></div></div>}
    {canViewInstances && <label className="governance-field"><span>Show</span>
      <select value={instanceStatus} onChange={(e) => setInstanceStatus(Number(e.target.value))}>
        <option value={0}>Running</option>
        <option value={1}>Approved</option>
        <option value={2}>Rejected</option>
        <option value={3}>Cancelled</option>
      </select></label>}
    {canViewInstances && <RecordTable><table className="governance-table">
      <thead><tr><th>Subject</th><th>Domain</th><th>Stage</th><th>Status</th><th>Requested</th><th>Actions</th></tr></thead>
      <tbody>{instances.map((i) => <tr key={i.id}>
        <td>{String(i.subjectType)}<br /><small>{String(i.subjectId)}</small></td>
        <td>{String(i.domain)}</td>
        <td>{String(i.currentStageSequence)}</td>
        <td>{instanceStatusLabels[Number(i.status)] ?? String(i.status)}</td>
        <td>{i.requestedAtUtc ? new Date(String(i.requestedAtUtc)).toLocaleString() : ''}</td>
        <td>{Number(i.status) === 0 && canApprove
          ? <>
            <button className="governance-action" onClick={() => setDecision({ instance: i, decision: 'Approve' })}>Approve</button>
            <button className="governance-action" onClick={() => setDecision({ instance: i, decision: 'Reject' })}>Reject</button>
          </>
          : null}</td>
      </tr>)}</tbody>
    </table></RecordTable>}
    {canViewInstances && !instances.length && <p>No instances in this view.</p>}
    {decision && <WorkspaceFormDialog title={`${decision.decision} workflow`} section="Approvals" brand="Workflow" busy={busy} error={error} onClose={() => setDecision(null)}><form className="governance-form" onSubmit={(e) => void decide(e)}>
      <h3>{decision.decision} · {String(decision.instance.subjectType)}</h3>
      <label className="governance-field"><span>Comment{decision.decision === 'Reject' ? ' (required where configured)' : ''}</span>
        <input name="comment" /></label>
      <button className="governance-primary" disabled={busy}>{decision.decision}</button>
      <button type="button" className="governance-action" disabled={busy} onClick={() => setDecision(null)}>Cancel</button>
    </form></WorkspaceFormDialog>}

    {canViewMatrix && <div className="governance-heading"><div><p className="workspace-eyebrow">Workflow</p><h2>Approval matrix</h2></div></div>}
    {canViewMatrix && canCreateMatrix && <button className="governance-primary" onClick={() => setMatrixEditing(true)}>Add approval rule</button>}
    {canViewMatrix && <RecordTable><table className="governance-table">
      <thead><tr><th>Domain</th><th>Stage</th><th>Role</th><th>Position</th><th>Permission</th><th>Priority</th></tr></thead>
      <tbody>{matrix.map((m) => <tr key={m.id}>
        <td>{String(m.domain)}</td>
        <td>{String(m.stageSequence)}</td>
        <td>{m.eligibleRoleCode ? String(m.eligibleRoleCode) : '—'}</td>
        <td>{m.eligiblePositionCode ? String(m.eligiblePositionCode) : '—'}</td>
        <td>{m.eligiblePermissionCode ? String(m.eligiblePermissionCode) : '—'}</td>
        <td>{String(m.priority)}</td>
      </tr>)}</tbody>
    </table></RecordTable>}
    {canViewMatrix && !matrix.length && <p>No approval rules configured.</p>}
    {matrixEditing && <WorkspaceFormDialog title="Add approval rule" section="Approval matrix" brand="Workflow" busy={busy} error={error} onClose={() => setMatrixEditing(false)}><form className="governance-form" onSubmit={(e) => void saveMatrix(e)}>
      <h3>Add approval rule</h3>
      <label className="governance-field"><span>Domain</span><input name="domain" required /></label>
      <label className="governance-field"><span>Organization unit</span>{units.length ? <select name="organizationUnitId" defaultValue="">
        <option value="">None</option>{units.map((u) => <option key={u.id} value={u.id}>{String(u.name)}</option>)}</select>
        : <input name="organizationUnitId" placeholder="Optional unit ID" />}</label>
      <label className="governance-field"><span>Stage sequence</span><input name="stageSequence" type="number" min={1} defaultValue={1} /></label>
      <label className="governance-field"><span>Min amount</span><input name="minAmount" type="number" step="0.01" /></label>
      <label className="governance-field"><span>Max amount</span><input name="maxAmount" type="number" step="0.01" /></label>
      <label className="governance-field"><span>Eligible role code</span><input name="eligibleRoleCode" placeholder="parish-administrator" /></label>
      <label className="governance-field"><span>Eligible position code</span><input name="eligiblePositionCode" /></label>
      <label className="governance-field"><span>Eligible permission</span><input name="eligiblePermissionCode" placeholder="registry.memberships:Approve" /></label>
      <label className="governance-field"><span>Priority</span><input name="priority" type="number" defaultValue={0} /></label>
      <button className="governance-primary" disabled={busy}>Save</button>
      <button type="button" className="governance-action" disabled={busy} onClick={() => setMatrixEditing(false)}>Cancel</button>
    </form></WorkspaceFormDialog>}
  </div>;
}
