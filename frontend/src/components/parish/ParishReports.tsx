import { useCallback, useEffect, useState } from 'react';
import { getParishData } from '../../api';
import { useTranslation } from '../../i18n';
import { downloadCsv, formatDateTime, todayIso } from './helpers';
import type { ParishReport } from './types';

type Props = {
  accessToken: string;
  revision: number;
};

type ReportKey = 'registrations' | 'activeInactive' | 'households' | 'gender' | 'age' | 'membershipStatus' | 'sacraments' | 'unitMembership';

const REPORTS: { id: string; key: ReportKey; dateRange?: boolean }[] = [
  { id: 'registrations', key: 'registrations', dateRange: true },
  { id: 'active-inactive', key: 'activeInactive', dateRange: true },
  { id: 'households', key: 'households', dateRange: false },
  { id: 'gender', key: 'gender', dateRange: false },
  { id: 'age', key: 'age', dateRange: false },
  { id: 'membership-status', key: 'membershipStatus', dateRange: false },
  { id: 'sacraments', key: 'sacraments', dateRange: true },
  { id: 'unit-membership', key: 'unitMembership', dateRange: false },
];

export function ParishReports({ accessToken, revision }: Props) {
  const { t } = useTranslation();
  const copy = t.parish.reports;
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
            <span>{copy.report}</span>
            <select value={reportKey} onChange={(event) => setReportKey(event.target.value)}>
              {REPORTS.map((entry) => <option key={entry.id} value={entry.id}>{copy.options[entry.key].label}</option>)}
            </select>
          </label>
          {usesDateRange ? (
            <>
              <label className="pp-filter">
                <span>{copy.fromDate}</span>
                <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
              </label>
              <label className="pp-filter">
                <span>{copy.toDate}</span>
                <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
              </label>
              {from || to ? (
                <button type="button" className="governance-action pp-filter-reset" onClick={() => { setFrom(''); setTo(''); }}>
                  {copy.allTime}
                </button>
              ) : null}
            </>
          ) : null}
        </div>
        <div className="pp-toolbar-actions">
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)} disabled={loading}>{copy.refresh}</button>
          <button type="button" className="governance-primary pp-primary-button" onClick={exportCsv} disabled={!report || loading || report.rows.length === 0}>
            {copy.exportCsv}
          </button>
        </div>
      </div>

      {dateRangeInvalid ? <p className="governance-feedback is-error" role="alert">{copy.invalidRange}</p> : null}
      {error ? (
        <div className="pp-state pp-state-error" role="alert">
          <p>{error}</p>
          <button type="button" className="governance-action" onClick={() => setLocalRevision((value) => value + 1)}>{t.parish.common.tryAgain}</button>
        </div>
      ) : null}

      {loading && !report ? (
        <p className="pp-state" role="status">{copy.building}</p>
      ) : report && !dateRangeInvalid ? (
        <section className="pp-report" aria-label={report.title}>
          <header className="pp-report-head">
            <div>
              <p className="workspace-eyebrow">{copy.eyebrow}</p>
              <h3>{report.title}</h3>
              <p className="governance-muted">{report.description}</p>
            </div>
            <div className="pp-report-meta">
              <span className="pp-chip">{report.periodLabel}</span>
              <small>{copy.generated(formatDateTime(report.generatedAtUtc))}</small>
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
                  <tr><td className="governance-empty" colSpan={report.columns.length}>{copy.empty}</td></tr>
                ) : null}
                {report.rows.map((row, rowIndex) => (
                  <tr key={`${report.report}-${rowIndex}`}>
                    {row.map((cell, cellIndex) => <td key={cellIndex}>{cell}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {loading ? <p className="governance-muted pp-result-count" role="status">{copy.updating}</p> : null}
        </section>
      ) : null}
    </div>
  );
}
