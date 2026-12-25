import { Children, cloneElement, isValidElement, useId, useState, type ReactElement, type ReactNode } from 'react';

type ElementWithChildren = ReactElement<{ children?: ReactNode; colSpan?: number; 'aria-sort'?: 'ascending' | 'descending' | 'none' }>;

function elements(node: ReactNode, type: string): ElementWithChildren[] {
  return Children.toArray(node).filter((child): child is ElementWithChildren =>
    isValidElement(child) && child.type === type);
}

function cellText(node: ReactNode): string {
  if (typeof node === 'string' || typeof node === 'number') return String(node);
  if (Array.isArray(node)) return node.map(cellText).join(' ');
  if (!isValidElement<{ children?: ReactNode }>(node)) return '';
  if (typeof node.type === 'string' && ['button', 'details', 'svg'].includes(node.type)) return '';
  return cellText(node.props.children);
}

const collator = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' });

/** Search and sort the records already loaded in a table. */
export function RecordTable({ children, label = 'records', sortable = true }: { children: ReactElement; label?: string; sortable?: boolean }) {
  const [query, setQuery] = useState('');
  const [pointerFocus, setPointerFocus] = useState(false);
  const [sort, setSort] = useState<{ column: number; direction: 'ascending' | 'descending' } | null>(null);
  const searchId = useId();
  const table = children as ElementWithChildren;
  const head = elements(table.props.children, 'thead')[0];
  const body = elements(table.props.children, 'tbody')[0];
  const headerRow = head && elements(head.props.children, 'tr')[0];
  const headers = headerRow ? elements(headerRow.props.children, 'th') : [];
  const rows = body ? elements(body.props.children, 'tr') : [];
  const records = rows.filter(row => !elements(row.props.children, 'td').some(cell => (cell.props.colSpan ?? 1) > 1));
  const normalizedQuery = query.trim().toLocaleLowerCase();
  const matching = records.filter(row => !normalizedQuery || cellText(row).toLocaleLowerCase().includes(normalizedQuery));
  const ordered = sort ? [...matching].sort((a, b) => {
    const value = (row: ElementWithChildren) => cellText(elements(row.props.children, 'td')[sort.column]).trim();
    return collator.compare(value(a), value(b)) * (sort.direction === 'ascending' ? 1 : -1);
  }) : matching;
  const newHead = head && headerRow ? cloneElement(head, undefined, cloneElement(headerRow, undefined, headers.map((header, index) => {
    const name = cellText(header).trim();
    if (!sortable || !name || /^(actions?|edit|workflow)$/i.test(name)) return cloneElement(header, { key: index });
    const direction = sort?.column === index ? sort.direction : 'none';
    return cloneElement(header, { key: index, 'aria-sort': direction }, <button type="button" className="record-sort-button"
      onClick={() => setSort(previous => previous?.column === index
        ? { column: index, direction: previous.direction === 'ascending' ? 'descending' : 'ascending' }
        : { column: index, direction: 'ascending' })}>
      {header.props.children}<span className="record-sort-indicator" aria-hidden="true">{direction === 'ascending' ? '↑' : direction === 'descending' ? '↓' : '↕'}</span>
    </button>);
  }))) : head;
  const statusColumns = new Set(headers.flatMap((header, index) => /^status$/i.test(cellText(header).trim()) ? [index] : []));
  const decorated = ordered.map(row => cloneElement(row, undefined, Children.map(row.props.children, (cell, index) => {
    if (!isValidElement<{ children?: ReactNode }>(cell) || cell.type !== 'td' || !statusColumns.has(index)) return cell;
    const value = cellText(cell).trim();
    const tone = /^(active|approved|completed|posted|paid)$/i.test(value) ? 'positive'
      : /^(pending|draft|in progress)$/i.test(value) ? 'pending'
      : /^(inactive|rejected|cancelled|failed)$/i.test(value) ? 'muted' : 'neutral';
    return cloneElement(cell, undefined, <span className="record-status" data-tone={tone}>{cell.props.children}</span>);
  })));
  const newBody = body ? cloneElement(body, undefined, records.length === 0 ? rows : decorated.length ? decorated :
    <tr><td className="governance-empty" colSpan={Math.max(headers.length, 1)}>No matching records. Try another search.</td></tr>) : body;
  const parts = Children.map(table.props.children, child => isValidElement(child) && child.type === 'thead'
    ? newHead : isValidElement(child) && child.type === 'tbody' ? newBody : child);
  return <div className="governance-table-wrap record-table">
    <div className="record-table-toolbar">
      <div className="record-table-search" data-pointer-focus={pointerFocus || undefined}
        onPointerDown={() => setPointerFocus(true)} onBlur={() => setPointerFocus(false)}>
        <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true"><circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 4 4"/></svg>
        <label className="sr-only" htmlFor={searchId}>Search {label}</label>
        <input id={searchId} type="search" placeholder="Search records…" value={query} onChange={event => setQuery(event.target.value)} />
      </div>
      <span className="record-table-count" role="status">{matching.length} {matching.length === 1 ? 'record' : 'records'}</span>
    </div>
    <div className="record-table-scroll" tabIndex={0} role="region" aria-label={label + ' table'}>
      {cloneElement(table, undefined, parts)}
    </div>
  </div>;
}
