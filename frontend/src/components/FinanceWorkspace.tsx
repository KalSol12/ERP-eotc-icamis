import { RecordTable } from './ui/RecordTable';
import { WorkspaceFormDialog } from './ui/WorkspaceFormDialog';
import { useEffect, useState, type FormEvent } from 'react';
import { getBusinessData, getFinanceData, saveFinanceData } from '../api';

type Props = { accessToken: string; permissions: string[] };
type Row = { id: string; [key: string]: unknown };
type TabId = 'accounts' | 'cash-accounts' | 'budgets' | 'vouchers' | 'member-dues' | 'reports';
type ReportKind = 'trial-balance' | 'income-expense' | 'budget-variance';
type Line = { accountId: string; debit: string; credit: string; description: string };
type ReportRow = {
  code: string;
  name: string;
  accountType: string;
  debit?: number;
  credit?: number;
  balance?: number;
  amount?: number;
};
type TrialBalance = { rows: ReportRow[]; totalDebit: number; totalCredit: number; isBalanced: boolean };
type IncomeExpense = { income: ReportRow[]; expenses: ReportRow[]; totalIncome: number; totalExpense: number; net: number };
type VarianceRow = { accountCode: string; accountName: string; budget: number; actual: number; variance: number };

const TABS: {
  id: TabId;
  label: string;
  page: string;
  route: string;
  columns: { key: string; label: string }[];
}[] = [
  {
    id: 'accounts',
    label: 'Chart of accounts',
    page: 'finance.accounts',
    route: 'accounts',
    columns: [
      { key: 'code', label: 'Code' },
      { key: 'name', label: 'Name' },
      { key: 'accountType', label: 'Type' },
      { key: 'isPostable', label: 'Postable' },
      { key: 'isActive', label: 'Active' },
    ],
  },
  {
    id: 'cash-accounts',
    label: 'Cash accounts',
    page: 'finance.cashaccounts',
    route: 'cash-accounts',
    columns: [
      { key: 'name', label: 'Name' },
      { key: 'kind', label: 'Kind' },
      { key: 'glAccountId', label: 'GL account' },
      { key: 'bankName', label: 'Bank' },
      { key: 'accountNumber', label: 'Account #' },
    ],
  },
  {
    id: 'budgets',
    label: 'Budgets',
    page: 'finance.budgets',
    route: 'budgets',
    columns: [
      { key: 'fiscalPeriodId', label: 'Fiscal period' },
      { key: 'accountId', label: 'Account' },
      { key: 'amount', label: 'Amount' },
      { key: 'notes', label: 'Notes' },
    ],
  },
  {
    id: 'vouchers',
    label: 'Vouchers',
    page: 'finance.vouchers',
    route: 'vouchers',
    columns: [
      { key: 'number', label: 'Number' },
      { key: 'voucherType', label: 'Type' },
      { key: 'voucherDate', label: 'Date' },
      { key: 'partyName', label: 'Party' },
      { key: 'totalDebit', label: 'Debit' },
      { key: 'totalCredit', label: 'Credit' },
      { key: 'status', label: 'Status' },
    ],
  },
  {
    id: 'member-dues',
    label: 'Member dues',
    page: 'finance.memberdues',
    route: 'member-dues',
    columns: [
      { key: 'memberName', label: 'Member' },
      { key: 'memberReference', label: 'Reference' },
      { key: 'amount', label: 'Amount' },
      { key: 'amountPaid', label: 'Paid' },
      { key: 'status', label: 'Status' },
    ],
  },
  { id: 'reports', label: 'Reports', page: 'finance.reports', route: 'reports', columns: [] },
];

const ACCOUNT_TYPES = ['Asset', 'Liability', 'Equity', 'Income', 'Expense'];
const CASH_KINDS = ['Cash', 'Bank'];
const VOUCHER_TYPES = ['Receipt', 'Payment', 'Journal'];

const clean = (v: FormDataEntryValue | null) => {
  const s = String(v ?? '').trim();
  return s === '' ? null : s;
};

const emptyLine = (): Line => ({ accountId: '', debit: '', credit: '', description: '' });

export function FinanceWorkspace({ accessToken, permissions }: Props) {
  const visible = TABS.filter((tab) => permissions.includes(`${tab.page}:View`));
  const [tab, setTab] = useState<TabId>(visible[0]?.id ?? 'accounts');
  const selected = visible.find((t) => t.id === tab) ?? visible[0];
  const [rows, setRows] = useState<Row[]>([]);
  const [accounts, setAccounts] = useState<Row[]>([]);
  const [periods, setPeriods] = useState<Row[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const [lines, setLines] = useState<Line[]>([emptyLine(), emptyLine()]);
  const [reportKind, setReportKind] = useState<ReportKind>('trial-balance');
  const [report, setReport] = useState<unknown>(null);
  const tabId = selected?.id;

  useEffect(() => {
    if (!tabId) return;
    let active = true;
    setError('');
    setRows([]);
    setReport(null);
    if (selected && selected.route !== 'reports') {
      void getFinanceData<Row[]>(selected.route, accessToken)
        .then((data) => { if (active) setRows(data); })
        .catch((e: Error) => { if (active) setError(e.message); });
    }
    void getFinanceData<Row[]>('accounts', accessToken).then((d) => { if (active) setAccounts(d); }).catch(() => {});
    void getBusinessData<Row[]>('platform/fiscal-periods', accessToken).then((d) => { if (active) setPeriods(d); }).catch(() => {});
    return () => { active = false; };
  }, [tabId, accessToken, revision]);

  function accountLabel(id: unknown): string {
    const account = accounts.find((a) => a.id === id);
    return account ? `${String(account.code)} — ${String(account.name)}` : String(id ?? '—');
  }

  function periodLabel(id: unknown): string {
    const period = periods.find((p) => p.id === id);
    return period ? `${String(period.name)} (${String(period.state)})` : String(id ?? '—');
  }

  function displayCell(key: string, row: Row): string {
    if (key === 'glAccountId' || key === 'accountId') return accountLabel(row[key]);
    if (key === 'fiscalPeriodId') return periodLabel(row.fiscalPeriodId);
    if (typeof row[key] === 'boolean') return row[key] ? 'Yes' : 'No';
    const val = row[key];
    return val === null || val === undefined || val === '' ? '—' : String(val);
  }

  async function run(path: string, method: 'POST' | 'PUT' | 'DELETE', body: object | null, msg: string) {
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await saveFinanceData(path, method, body, accessToken);
      setShowForm(false);
      setNotice(msg);
      setRevision((n) => n + 1);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to save.');
    } finally {
      setBusy(false);
    }
  }

  async function loadReport(kind: ReportKind) {
    setBusy(true);
    setError('');
    setReport(null);
    setReportKind(kind);
    try {
      setReport(await getFinanceData<unknown>(`reports/${kind}`, accessToken));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Unable to load the report.');
    } finally {
      setBusy(false);
    }
  }

  function setLine(index: number, patch: Partial<Line>) {
    setLines((prev) => prev.map((line, i) => (i === index ? { ...line, ...patch } : line)));
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selected) return;
    const d = new FormData(event.currentTarget);

    if (selected.id === 'accounts') {
      await run('accounts', 'POST', {
        code: clean(d.get('code')),
        name: String(d.get('name') ?? '').trim(),
        nameAm: clean(d.get('nameAm')),
        accountType: String(d.get('accountType') ?? 'Asset'),
        parentId: clean(d.get('parentId')),
        isPostable: d.get('isPostable') === 'on',
        sortOrder: Number(d.get('sortOrder') ?? 0),
        description: clean(d.get('description')),
      }, 'Account saved.');
    } else if (selected.id === 'cash-accounts') {
      await run('cash-accounts', 'POST', {
        name: String(d.get('name') ?? '').trim(),
        kind: String(d.get('kind') ?? 'Cash'),
        glAccountId: String(d.get('glAccountId') ?? ''),
        bankName: clean(d.get('bankName')),
        accountNumber: clean(d.get('accountNumber')),
      }, 'Cash account saved.');
    } else if (selected.id === 'budgets') {
      await run('budgets', 'POST', {
        fiscalPeriodId: String(d.get('fiscalPeriodId') ?? ''),
        accountId: String(d.get('accountId') ?? ''),
        amount: Number(d.get('amount') ?? 0),
        organizationUnitId: clean(d.get('organizationUnitId')),
        notes: clean(d.get('notes')),
      }, 'Budget saved.');
    } else if (selected.id === 'member-dues') {
      await run('member-dues', 'POST', {
        fiscalPeriodId: String(d.get('fiscalPeriodId') ?? ''),
        memberReference: String(d.get('memberReference') ?? '').trim(),
        memberName: String(d.get('memberName') ?? '').trim(),
        amount: Number(d.get('amount') ?? 0),
        notes: clean(d.get('notes')),
      }, 'Member due saved.');
    } else if (selected.id === 'vouchers') {
      await run('vouchers', 'POST', {
        number: clean(d.get('number')),
        voucherType: String(d.get('voucherType') ?? 'Journal'),
        voucherDate: String(d.get('voucherDate') ?? ''),
        reference: clean(d.get('reference')),
        description: clean(d.get('description')),
        organizationUnitId: clean(d.get('organizationUnitId')),
        partyName: clean(d.get('partyName')),
        lines: lines.map((line) => ({
          accountId: line.accountId,
          debit: Number(line.debit || 0),
          credit: Number(line.credit || 0),
          description: line.description.trim() === '' ? null : line.description.trim(),
        })),
      }, 'Voucher saved.');
    }
  }

  if (!selected) return <p>No Finance pages are available with your current permissions.</p>;
  const canCreate = permissions.includes(`${selected.page}:Create`);
  const canEdit = permissions.includes(`${selected.page}:Edit`);
  const canApprove = permissions.includes(`${selected.page}:Approve`);
  const canReject = permissions.includes(`${selected.page}:Reject`);
  const showActions = selected.id === 'accounts' || selected.id === 'vouchers' || selected.id === 'member-dues';

  function renderReport() {
    if (!report) {
      return <p className="governance-empty">Choose a report to load.</p>;
    }
    if (reportKind === 'trial-balance') {
      const data = report as TrialBalance;
      return (
        <div className="governance-table-wrap">
          <table className="governance-table">
            <thead>
              <tr><th>Code</th><th>Account</th><th>Type</th><th>Debit</th><th>Credit</th><th>Balance</th></tr>
            </thead>
            <tbody>
              {data.rows.map((row) => (
                <tr key={row.code}>
                  <td>{row.code}</td>
                  <td>{row.name}</td>
                  <td>{row.accountType}</td>
                  <td>{row.debit}</td>
                  <td>{row.credit}</td>
                  <td>{row.balance}</td>
                </tr>
              ))}
              <tr>
                <td colSpan={3}><strong>Total</strong></td>
                <td><strong>{data.totalDebit}</strong></td>
                <td><strong>{data.totalCredit}</strong></td>
                <td><strong>{data.isBalanced ? 'Balanced' : 'Out of balance'}</strong></td>
              </tr>
            </tbody>
          </table>
        </div>
      );
    }
    if (reportKind === 'income-expense') {
      const data = report as IncomeExpense;
      return (
        <div className="governance-table-wrap">
          <table className="governance-table">
            <thead>
              <tr><th>Code</th><th>Account</th><th>Amount</th></tr>
            </thead>
            <tbody>
              <tr><td colSpan={3}><strong>Income</strong></td></tr>
              {data.income.map((row) => (
                <tr key={row.code}><td>{row.code}</td><td>{row.name}</td><td>{row.amount}</td></tr>
              ))}
              <tr><td colSpan={2}><strong>Total income</strong></td><td><strong>{data.totalIncome}</strong></td></tr>
              <tr><td colSpan={3}><strong>Expenses</strong></td></tr>
              {data.expenses.map((row) => (
                <tr key={row.code}><td>{row.code}</td><td>{row.name}</td><td>{row.amount}</td></tr>
              ))}
              <tr><td colSpan={2}><strong>Total expense</strong></td><td><strong>{data.totalExpense}</strong></td></tr>
              <tr><td colSpan={2}><strong>Net</strong></td><td><strong>{data.net}</strong></td></tr>
            </tbody>
          </table>
        </div>
      );
    }
    const data = report as VarianceRow[];
    return (
      <div className="governance-table-wrap">
        <table className="governance-table">
          <thead>
            <tr><th>Code</th><th>Account</th><th>Budget</th><th>Actual</th><th>Variance</th></tr>
          </thead>
          <tbody>
            {data.map((row) => (
              <tr key={`${row.accountCode}-${row.accountName}`}>
                <td>{row.accountCode}</td>
                <td>{row.accountName}</td>
                <td>{row.budget}</td>
                <td>{row.actual}</td>
                <td>{row.variance}</td>
              </tr>
            ))}
            {!data.length && <tr><td className="governance-empty" colSpan={5}>No records found.</td></tr>}
          </tbody>
        </table>
      </div>
    );
  }

  return (
    <div className="governance-workspace">
      <div className="governance-heading">
        <div>
          <p className="workspace-eyebrow">Finance</p>
          <h2>{selected.label}</h2>
        </div>
      </div>

      <nav className="governance-tabs" aria-label="Finance sections">
        {visible.map((item) => (
          <button
            key={item.id}
            className={item.id === selected.id ? 'governance-tab is-active' : 'governance-tab'}
            onClick={() => { setTab(item.id); setShowForm(false); setError(''); setNotice(''); }}
          >
            {item.label}
          </button>
        ))}
      </nav>

      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}
      {notice && <p className="governance-feedback" role="status">{notice}</p>}

      {selected.id === 'reports' ? (
        <>
          <div className="registry-actions-row">
            <button className="governance-action" disabled={busy} onClick={() => void loadReport('trial-balance')}>Trial balance</button>
            <button className="governance-action" disabled={busy} onClick={() => void loadReport('income-expense')}>Income &amp; expense</button>
            <button className="governance-action" disabled={busy} onClick={() => void loadReport('budget-variance')}>Budget variance</button>
          </div>
          {renderReport()}
        </>
      ) : (
        <>
          {canCreate && selected.id !== 'vouchers' && (
            <div>
              <button className="governance-primary" type="button" onClick={() => setShowForm((open) => !open)}>
                {showForm ? 'Hide form' : 'Add record'}
              </button>
            </div>
          )}
          {canCreate && selected.id === 'vouchers' && (
            <div>
              <button className="governance-primary" type="button" onClick={() => {
                setShowForm((open) => !open);
                setLines([emptyLine(), emptyLine()]);
              }}>
                {showForm ? 'Hide form' : 'New voucher'}
              </button>
            </div>
          )}

          {showForm && (
            <WorkspaceFormDialog title={`Add ${selected.label}`} section={selected.label} brand="Finance" busy={busy} error={error} onClose={() => setShowForm(false)}><form className="governance-form" onSubmit={(e) => void submit(e)}>
              <h3>New {selected.label}</h3>

              {selected.id === 'accounts' && (
                <>
                  <label className="governance-field"><span>Code</span><input name="code" required /></label>
                  <label className="governance-field"><span>Name</span><input name="name" required /></label>
                  <label className="governance-field"><span>Name (Amharic)</span><input name="nameAm" /></label>
                  <label className="governance-field"><span>Type</span>
                    <select name="accountType" defaultValue="Asset">
                      {ACCOUNT_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Parent account</span>
                    <select name="parentId" defaultValue="">
                      <option value="">None</option>
                      {accounts.filter((a) => a.accountType).map((a) => (
                        <option key={a.id} value={a.id}>{`${String(a.code)} — ${String(a.name)}`}</option>
                      ))}
                    </select>
                  </label>
                  <label className="governance-field"><span>Sort order</span><input name="sortOrder" type="number" defaultValue="0" /></label>
                  <label className="governance-checkbox"><input name="isPostable" type="checkbox" /> Postable (leaf account)</label>
                  <label className="governance-field"><span>Description</span><input name="description" /></label>
                </>
              )}

              {selected.id === 'cash-accounts' && (
                <>
                  <label className="governance-field"><span>Name</span><input name="name" required /></label>
                  <label className="governance-field"><span>Kind</span>
                    <select name="kind" defaultValue="Cash">
                      {CASH_KINDS.map((k) => <option key={k} value={k}>{k}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>GL account</span>
                    <select name="glAccountId" required defaultValue="">
                      <option value="">Select account</option>
                      {accounts.map((a) => <option key={a.id} value={a.id}>{`${String(a.code)} — ${String(a.name)}`}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Bank name</span><input name="bankName" /></label>
                  <label className="governance-field"><span>Account number</span><input name="accountNumber" /></label>
                </>
              )}

              {selected.id === 'budgets' && (
                <>
                  <label className="governance-field"><span>Fiscal period</span>
                    <select name="fiscalPeriodId" required defaultValue="">
                      <option value="">Select period</option>
                      {periods.map((p) => <option key={p.id} value={p.id}>{`${String(p.name)} (${String(p.state)})`}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Account</span>
                    <select name="accountId" required defaultValue="">
                      <option value="">Select account</option>
                      {accounts.map((a) => <option key={a.id} value={a.id}>{`${String(a.code)} — ${String(a.name)}`}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Amount</span><input name="amount" type="number" step="0.01" min={0} required /></label>
                  <label className="governance-field"><span>Notes</span><input name="notes" /></label>
                </>
              )}

              {selected.id === 'member-dues' && (
                <>
                  <label className="governance-field"><span>Fiscal period</span>
                    <select name="fiscalPeriodId" required defaultValue="">
                      <option value="">Select period</option>
                      {periods.map((p) => <option key={p.id} value={p.id}>{`${String(p.name)} (${String(p.state)})`}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Member reference</span><input name="memberReference" required /></label>
                  <label className="governance-field"><span>Member name</span><input name="memberName" required /></label>
                  <label className="governance-field"><span>Amount</span><input name="amount" type="number" step="0.01" min={0} required /></label>
                  <label className="governance-field"><span>Notes</span><input name="notes" /></label>
                </>
              )}

              {selected.id === 'vouchers' && (
                <>
                  <label className="governance-field"><span>Number (blank = auto)</span><input name="number" /></label>
                  <label className="governance-field"><span>Type</span>
                    <select name="voucherType" defaultValue="Journal">
                      {VOUCHER_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}
                    </select>
                  </label>
                  <label className="governance-field"><span>Voucher date</span><input name="voucherDate" type="date" required /></label>
                  <label className="governance-field"><span>Reference</span><input name="reference" /></label>
                  <label className="governance-field"><span>Party</span><input name="partyName" /></label>
                  <label className="governance-field"><span>Description</span><input name="description" /></label>
                  <label className="governance-field"><span>Organization unit</span><input name="organizationUnitId" /></label>

                  <div className="registry-span-full">
                    <h4>Lines</h4>
                    {lines.map((line, index) => (
                      <div className="registry-actions-row" key={index}>
                        <select value={line.accountId} onChange={(e) => setLine(index, { accountId: e.target.value })} required>
                          <option value="">Account</option>
                          {accounts.map((a) => <option key={a.id} value={a.id}>{`${String(a.code)} — ${String(a.name)}`}</option>)}
                        </select>
                        <input aria-label="Debit" placeholder="Debit" type="number" step="0.01" min={0} value={line.debit}
                          onChange={(e) => setLine(index, { debit: e.target.value, credit: '' })} />
                        <input aria-label="Credit" placeholder="Credit" type="number" step="0.01" min={0} value={line.credit}
                          onChange={(e) => setLine(index, { credit: e.target.value, debit: '' })} />
                        <input aria-label="Line description" placeholder="Description" value={line.description}
                          onChange={(e) => setLine(index, { description: e.target.value })} />
                        <button className="governance-action is-destructive" type="button" disabled={lines.length <= 2}
                          onClick={() => setLines((prev) => prev.filter((_, i) => i !== index))}>Remove</button>
                      </div>
                    ))}
                    <button className="governance-action" type="button" onClick={() => setLines((prev) => [...prev, emptyLine()])}>Add line</button>
                  </div>
                </>
              )}

              <div className="registry-actions-row registry-span-full">
                <button className="governance-primary" disabled={busy}>Save</button>
                <button className="governance-action" type="button" onClick={() => setShowForm(false)}>Cancel</button>
              </div>
            </form></WorkspaceFormDialog>
          )}

          <RecordTable key={selected.id}><table className="governance-table">
              <thead>
                <tr>
                  {selected.columns.map((c) => <th key={c.key}>{c.label}</th>)}
                  {showActions && <th>Actions</th>}
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.id}>
                    {selected.columns.map((c) => <td key={c.key}>{displayCell(c.key, row)}</td>)}
                    {selected.id === 'accounts' && (
                      <td>
                        {canEdit && (
                          <button className="governance-action" disabled={busy}
                            onClick={() => void run(`accounts/${row.id}/status`, 'PUT', { isActive: !row.isActive }, 'Account status updated.')}>
                            {row.isActive ? 'Deactivate' : 'Activate'}
                          </button>
                        )}
                      </td>
                    )}
                    {selected.id === 'member-dues' && (
                      <td>
                        {canEdit && String(row.status) !== 'Paid' && (
                          <button className="governance-action" disabled={busy}
                            onClick={() => {
                              const input = window.prompt('Payment amount');
                              if (input === null) return;
                              const amount = Number(input);
                              if (!Number.isFinite(amount) || amount <= 0) { setError('Enter a payment amount greater than zero.'); return; }
                              void run(`member-dues/${row.id}/payments`, 'POST', { amount }, 'Payment recorded.');
                            }}>
                            Record payment
                          </button>
                        )}
                      </td>
                    )}
                    {selected.id === 'vouchers' && (
                      <td>
                        <div className="registry-actions-row">
                          {String(row.status) === 'Draft' && canEdit && (
                            <button className="governance-action" disabled={busy}
                              onClick={() => void run(`vouchers/${row.id}/submit`, 'POST', {}, 'Voucher submitted.')}>Submit</button>
                          )}
                          {String(row.status) === 'PendingApproval' && canApprove && (
                            <button className="governance-action" disabled={busy}
                              onClick={() => void run(`vouchers/${row.id}/approve`, 'POST', {}, 'Voucher approved.')}>Approve</button>
                          )}
                          {String(row.status) === 'PendingApproval' && canReject && (
                            <button className="governance-action is-destructive" disabled={busy}
                              onClick={() => {
                                const reason = window.prompt('Rejection reason') ?? undefined;
                                void run(`vouchers/${row.id}/reject`, 'POST', { reason }, 'Voucher rejected.');
                              }}>Reject</button>
                          )}
                          {String(row.status) === 'Approved' && canApprove && (
                            <button className="governance-action" disabled={busy}
                              onClick={() => void run(`vouchers/${row.id}/post`, 'POST', {}, 'Voucher posted.')}>Post</button>
                          )}
                          {String(row.status) !== 'Posted' && String(row.status) !== 'Cancelled' && canEdit && (
                            <button className="governance-action is-destructive" disabled={busy}
                              onClick={() => { if (window.confirm('Cancel this voucher?')) void run(`vouchers/${row.id}/cancel`, 'POST', {}, 'Voucher cancelled.'); }}>
                              Cancel
                            </button>
                          )}
                        </div>
                      </td>
                    )}
                  </tr>
                ))}
                {!rows.length && (
                  <tr>
                    <td className="governance-empty" colSpan={selected.columns.length + (showActions ? 1 : 0)}>
                      No records found.
                    </td>
                  </tr>
                )}
              </tbody>
            </table></RecordTable>
        </>
      )}
    </div>
  );
}
