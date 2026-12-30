import { useEffect, useId, useState } from 'react';
import { getParishData } from '../../api';
import { statusLabel, useDebouncedValue } from './helpers';
import type { MemberDirectoryPage } from './types';

export type PickedPerson = { personId: string; label: string };

type Props = {
  accessToken: string;
  value: PickedPerson | null;
  onChange: (value: PickedPerson | null) => void;
  label: string;
  placeholder?: string;
  excludePersonId?: string;
  required?: boolean;
  hint?: string;
};

/** Searches the parish member directory and returns a selected person. */
export function MemberPicker({ accessToken, value, onChange, label, placeholder, excludePersonId, required, hint }: Props) {
  const [term, setTerm] = useState('');
  const debounced = useDebouncedValue(term, 250);
  const [results, setResults] = useState<MemberDirectoryPage['items']>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const inputId = useId();

  useEffect(() => {
    const query = debounced.trim();
    if (!query) {
      setResults([]);
      setError('');
      return;
    }
    let active = true;
    setLoading(true);
    setError('');
    void getParishData<MemberDirectoryPage>(`members?search=${encodeURIComponent(query)}&pageSize=8`, accessToken)
      .then((page) => {
        if (active) setResults(page.items.filter((item) => item.personId !== excludePersonId));
      })
      .catch((e: Error) => {
        if (active) setError(e.message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [debounced, accessToken, excludePersonId]);

  if (value) {
    return (
      <div className="governance-field pp-picker">
        <span>{label}</span>
        <div className="pp-picked-person">
          <span className="pp-avatar" aria-hidden="true">{value.label.slice(0, 1).toUpperCase()}</span>
          <strong>{value.label}</strong>
          <button type="button" className="governance-action" onClick={() => onChange(null)}>Change</button>
        </div>
        {hint ? <small className="registry-field-hint">{hint}</small> : null}
      </div>
    );
  }

  return (
    <div className="governance-field pp-picker">
      <label htmlFor={inputId}>{label}</label>
      <input
        id={inputId}
        value={term}
        onChange={(event) => setTerm(event.target.value)}
        placeholder={placeholder ?? 'Search by name, member number or phone'}
        autoComplete="off"
        required={required}
        aria-describedby={error ? `${inputId}-error` : undefined}
      />
      {hint ? <small className="registry-field-hint">{hint}</small> : null}
      {loading ? <small className="registry-field-hint" role="status">Searching members…</small> : null}
      {error ? <small className="pp-field-error" id={`${inputId}-error`} role="alert">{error}</small> : null}
      {results.length > 0 ? (
        <ul className="pp-picker-results" aria-label={`${label} matches`}>
          {results.map((item) => (
            <li key={item.membershipId}>
              <button
                type="button"
                onClick={() => {
                  onChange({ personId: item.personId, label: `${item.fullName} · ${item.memberNumber}` });
                  setTerm('');
                  setResults([]);
                }}
              >
                <strong>{item.fullName}</strong>
                <small>{item.memberNumber} · {statusLabel(item.status)}</small>
              </button>
            </li>
          ))}
        </ul>
      ) : null}
      {!loading && !error && debounced.trim() && results.length === 0 ? (
        <small className="registry-field-hint">No members match “{debounced.trim()}”.</small>
      ) : null}
    </div>
  );
}
