import { useEffect, useState } from 'react';
import type { DualDateDto, MembershipStatus, SacramentType } from './types';

export const STATUS_OPTIONS: MembershipStatus[] = ['Active', 'Inactive', 'Transferred', 'Deceased'];
export const RELATIONSHIP_OPTIONS = ['Head', 'Spouse', 'Child', 'Parent', 'Other'] as const;
export const MARITAL_OPTIONS = ['Unknown', 'Single', 'Married', 'Widowed', 'Divorced', 'Monastic'] as const;
export const GENDER_OPTIONS = ['Male', 'Female'] as const;
export const AGE_GROUP_OPTIONS = [
  { value: 'child', label: 'Children (0-13)' },
  { value: 'youth', label: 'Youth (14-24)' },
  { value: 'adult', label: 'Adults (25-59)' },
  { value: 'senior', label: 'Seniors (60+)' },
  { value: 'unknown', label: 'Unknown age' },
];

export const SACRAMENT_OPTIONS: { value: SacramentType; label: string; short: string }[] = [
  { value: 'Baptism', label: 'Infant Baptism (የልደት/ክርስትና)', short: 'Infant Baptism' },
  { value: 'Marriage', label: 'Marriage (የጋብቻ)', short: 'Marriage' },
  { value: 'Funeral', label: 'Death & Burial (የሙታን)', short: 'Death & Burial' },
  { value: 'AdultConvertBaptism', label: 'Convert Baptism (የአዳዲስ ተጠማቂያን)', short: 'Convert Baptism' },
  { value: 'CatechumenEntry', label: 'Catechumen Entry', short: 'Catechumen Entry' },
];

export const SACRAMENT_GLYPHS: Record<SacramentType, string> = {
  Baptism: 'Baptism',
  Marriage: 'Marriage',
  Funeral: 'Funeral',
  AdultConvertBaptism: 'Convert',
  CatechumenEntry: 'Catechumen',
};

export function statusLabel(value: unknown): string {
  if (typeof value === 'number') return STATUS_OPTIONS[value] ?? String(value);
  if (typeof value === 'string' && value) return value;
  return '—';
}

export function sacramentLabel(value: unknown): string {
  const match = SACRAMENT_OPTIONS.find((option) => option.value === value || option.short === value);
  if (match) return match.label;
  if (typeof value === 'number' && SACRAMENT_OPTIONS[value]) return SACRAMENT_OPTIONS[value].label;
  return typeof value === 'string' && value ? value : '—';
}

export function sacramentShortLabel(value: unknown): string {
  const match = SACRAMENT_OPTIONS.find((option) => option.value === value || option.short === value);
  return match?.short ?? (typeof value === 'string' ? value : '—');
}

export function relationshipLabel(value: unknown): string {
  if (typeof value === 'number') return RELATIONSHIP_OPTIONS[value] ?? String(value);
  return typeof value === 'string' && value ? value : '—';
}

export function textOrDash(value: unknown): string {
  if (value === null || value === undefined) return '—';
  const text = String(value).trim();
  return text === '' ? '—' : text;
}

export function formatDate(value: unknown): string {
  if (typeof value !== 'string' || value.length < 10) return '—';
  const date = new Date(`${value.slice(0, 10)}T00:00:00`);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
}

export function formatDateTime(value: unknown): string {
  if (typeof value !== 'string' || !value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleString(undefined, { year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' });
}

export function formatDualDate(gregorian: unknown, dual?: DualDateDto | null): string {
  const ethiopian = dual?.ethiopian?.formattedAm;
  const gregorianText = typeof gregorian === 'string' && gregorian ? formatDate(gregorian) : '';
  if (gregorianText && ethiopian) return `${gregorianText} · ${ethiopian}`;
  return gregorianText || ethiopian || '—';
}

export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
}

export function memberLocationText(parts: { city?: string | null; subCity?: string | null; kebele?: string | null; address?: string | null }): string {
  const values = [parts.city, parts.subCity, parts.kebele].filter((value): value is string => Boolean(value && value.trim()));
  if (values.length > 0) return values.join(' / ');
  return parts.address?.trim() || '—';
}

export function useDebouncedValue<T>(value: T, delay = 300): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const timer = window.setTimeout(() => setDebounced(value), delay);
    return () => window.clearTimeout(timer);
  }, [value, delay]);
  return debounced;
}

export function toCsv(columns: string[], rows: string[][]): string {
  const escape = (cell: string) => {
    let text = cell ?? '';
    // Spreadsheet apps treat these leading characters as formulas; prefix so exported names stay text.
    if (/^[=+\-@\t\r]/.test(text)) text = `'${text}`;
    return /[",\n\r]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
  };
  return [columns, ...rows].map((row) => row.map(escape).join(',')).join('\r\n');
}

export function downloadCsv(filename: string, columns: string[], rows: string[][]): void {
  const blob = new Blob([`\uFEFF${toCsv(columns, rows)}`], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}

export function todayIso(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}
