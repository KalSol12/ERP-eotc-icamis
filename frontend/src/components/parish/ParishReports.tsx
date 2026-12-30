import { useCallback, useEffect, useState } from 'react';
import { getParishData } from '../../api';
import { downloadCsv, formatDateTime, todayIso } from './helpers';
import type { ParishReport } from './types';

type Props = {
  accessToken: string;
  revision: number;
};

const REPORTS: { id: string; label: string; description: string; dateRange?: boolean }[] = [
  { id: 'registrations', label: 'Member registration report', description: 'Memberships registered per month.', dateRange: true },
  { id: 'active-inactive', label: 'Active and inactive members report', description: 'Membership records with current status.', dateRange: true },
  { id: 'households', label: 'Household report', description: 'Households, heads and roster sizes.', dateRange: false },
  { id: 'gender', label: 'Gender distribution report', description: 'Registered people by gender.', dateRange: false },
  { id: 'age', label: 'Age distribution report', description: 'Registered people by age group.', dateRange: false },
  { id: 'membership-status', label: 'Membership status report', description: 'Current status distribution.', dateRange: false },
  { id: 'sacraments', label: 'Sacramental records report', description: 'Sacrament register entries by register type.', dateRange: true },
  { id: 'unit-membership', label: 'Organizational membership report', description: 'Active members assigned to organization units.', dateRange: false },
];

export function ParishReports({ accessToken, revision }: Props) {
  const [reportKey, setReportKey] = useState('registrations');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [report, setReport] = useState<ParishReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [localRevision, setLocalRevision] = useState(0);

  const selected = REPORTS.find((entry) => entry.id === reportKey) ?? REPORTS[0];
  const usesDateRange = Boolean(selected.dateRange);

  const load = useCallback(() => {
    let active = true;
    setLoading(true);
    setError('');
    const params = new URLSearchParams({ report: reportKey });
    if (usesDateRange) {
      if (from) params.set('from', from);
      if (to) params.set('to', to);
    }
    void getParishData<ParishReport>(`reports?${params.toString()}`, accessToken)
      .then((result) => { if (active) setReport(result); })
      .catch((e: Error) => { if (active) setError(e.message); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, reportKey, from, to, usesDateRange]);

  useEffect(() => load(), [load, revision, localRevision]);

  function exportCsv() {
    if (!report) return;
    downloadCsv(`parish-${report.report}-${todayIso()}.csv`, report.columns, report.rows);
  }

  const dateRangeInvalid = Boolean(usesDateRange && from && to && from > to);

  return (
    <div className="pp-section">
      <div className="pp-toolbar">
        <div className="pp-toolbar-main pp-report-controls">
          <label className="pp-filter pp-filter-wide">
            <span>Report</span>
            <select value={reportKey} onChange={(event) => setReportKey(event.target.value)}>
              {REPORTS.map((entry) => <option key={entry.id} value={entry.id}>{entry.label}</option>)}
            </select>
          </label>
          {usesDateRange ? (
            <>
              <label className="pp-filter">
                <span>From date</span>
                <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
              </label>
              <label className="pp-filter">
                <span>To date</span>
                <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
              </label>
              {from || to ? (
                <button type="button" className="governance-action pp-filter-reset" onClick={() => { setFrom(''); setTo(''); }}>
                  All time
                </button>
              ) : null}
            </>
          ) : null}
        </div>
        <div className="pp-toolbar-actions">
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)} disabled={loading}>Refresh</button>
          <button type="button" className="governance-primary pp-primary-button" onClick={exportCsv} disabled={!report || loading || report.rows.length === 0}>
            Export CSV
          </button>
        </div>
      </div>

      {dateRangeInvalid ? <p className="governance-feedback is-error" role="alert">The “From date” must be on or before the “To date”.</p> : null}
      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>Try again</button>
        </div>
      ) : null}

      {loading && !report ? (
        <p className="pp-state" role="status">Building the report from live parish records…</p>
      ) : report && !dateRangeInvalid ? (
        <section className="pp-report" aria-label={report.title}>
          <header className="pp-report-head">
            <div>
              <p className="workspace-eyebrow">Parish report</p>
              <h3>{report.title}</h3>
              <p className="governance-muted">{report.description}</p>
            </div>
            <div className="pp-report-meta">
              <span className="pp-chip">{report.periodLabel}</span>
              <small>Generated {formatDateTime(report.generatedAtUtc)}</small>
            </div>
          </header>

          {report.metrics.length > 0 ? (
            <div className="pp-report-metrics">
              {report.metrics.map((metric) => (
                <article key={metric.label} className="pp-stat">
                  <span className="pp-stat-label">{metric.label}</span>
                  <strong>{metric.value}</strong>
                </article>
              ))}
            </div>
          ) : null}

          <div className="governance-table-wrap">
            <table className="governance-table pp-table">
              <thead>
                <tr>
                  {report.columns.map((column) => <th scope="col" key={column}>{column}</th>)}
                </tr>
              </thead>
              <tbody>
                {report.rows.length === 0 ? (
                  <tr><td className="governance-empty" colSpan={report.columns.length}>No records fall within this report’s period.</td></tr>
                ) : null}
                {report.rows.map((row, rowIndex) => (
                  <tr key={`${report.report}-${rowIndex}`}>
                    {row.map((cell, cellIndex) => <td key={cellIndex}>{cell}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {loading ? <p className="governance-muted pp-result-count" role="status">Updating report…</p> : null}
        </section>
      ) : null}
    </div>
  );
}
