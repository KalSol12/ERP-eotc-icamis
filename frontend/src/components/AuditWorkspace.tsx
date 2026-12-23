import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData } from '../api';

type AuditEntry = {
  id: string;
  action: string;
  entityName: string;
  entityId: string;
  actorUserId: string | null;
  actorUserName: string | null;
  ipAddress: string | null;
  occurredAtUtc: string;
};

type AuditPage = { total: number; page: number; pageSize: number; items: AuditEntry[] };

type Filters = { entityName: string; entityId: string; from: string; to: string };

const emptyFilters: Filters = { entityName: '', entityId: '', from: '', to: '' };
const pageSize = 50;
const viewPermission = 'audit.entries:View';

export function AuditWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const canView = permissions.includes(viewPermission);
  const [entries, setEntries] = useState<AuditEntry[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [filters, setFilters] = useState<Filters>(emptyFilters);
  const [applied, setApplied] = useState<Filters>(emptyFilters);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!canView) return;
    let active = true;
    setLoading(true);
    setError('');
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (applied.entityName) params.set('entityName', applied.entityName);
    if (applied.entityId) params.set('entityId', applied.entityId);
    if (applied.from) params.set('from', applied.from);
    if (applied.to) params.set('to', applied.to);
    void getBusinessData<AuditPage>(`audit/entries?${params.toString()}`, accessToken)
      .then((data) => { if (active) { setEntries(data.items); setTotal(data.total); } })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, canView, page, applied]);

  if (!canView) return <p>You do not have access to the audit trail.</p>;

  function applyFilters(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setPage(1);
    setApplied(filters);
  }

  function clearFilters() {
    setFilters(emptyFilters);
    setApplied(emptyFilters);
    setPage(1);
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const formatTimestamp = (value: string) => {
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? value : date.toLocaleString();
  };

  return <div className="governance-workspace">
    <div className="governance-heading"><div><p className="workspace-eyebrow">Audit</p><h2>Audit trail</h2></div></div>
    {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
    <form className="governance-form" onSubmit={applyFilters}>
      <label className="governance-field"><span>Entity name</span>
        <input value={filters.entityName} placeholder="e.g. Household"
          onChange={(e) => setFilters({ ...filters, entityName: e.target.value })} /></label>
      <label className="governance-field"><span>Entity id</span>
        <input value={filters.entityId} onChange={(e) => setFilters({ ...filters, entityId: e.target.value })} /></label>
      <label className="governance-field"><span>From</span>
        <input type="date" value={filters.from} onChange={(e) => setFilters({ ...filters, from: e.target.value })} /></label>
      <label className="governance-field"><span>To</span>
        <input type="date" value={filters.to} onChange={(e) => setFilters({ ...filters, to: e.target.value })} /></label>
      <button className="governance-primary" disabled={loading}>Apply</button>
      <button type="button" className="governance-action" disabled={loading} onClick={clearFilters}>Clear</button>
    </form>
    {loading && <p role="status">Loading…</p>}
    {!loading && entries.length === 0 && <p>No audit entries match the filters.</p>}
    <div className="governance-table-wrap"><table className="governance-table">
      <thead><tr><th>When</th><th>Action</th><th>Entity</th><th>Entity id</th><th>Actor</th><th>IP</th></tr></thead>
      <tbody>{entries.map((entry) => <tr key={entry.id}>
        <td>{formatTimestamp(entry.occurredAtUtc)}</td>
        <td>{entry.action}</td>
        <td>{entry.entityName}</td>
        <td>{entry.entityId}</td>
        <td>{entry.actorUserName ?? entry.actorUserId ?? '—'}</td>
        <td>{entry.ipAddress ?? '—'}</td>
      </tr>)}</tbody>
    </table></div>
    <div className="governance-heading">
      <span>Page {page} of {totalPages} • {total} entries</span>
      <button className="governance-action" disabled={loading || page <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>Previous</button>
      <button className="governance-action" disabled={loading || page >= totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
    </div>
  </div>;
}
