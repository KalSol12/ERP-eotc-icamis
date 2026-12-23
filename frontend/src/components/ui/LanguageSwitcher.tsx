export type Language = 'en' | 'am';

export function LanguageSwitcher({ value, onChange }: {
  value: Language;
  onChange: (language: Language) => void;
}) {
  const next = value === 'en' ? 'am' : 'en';
  return (
    <button type="button" className="language-picker" onClick={() => onChange(next)}
      aria-label={value === 'en' ? 'Switch to Amharic' : 'Switch to English'}
      title={value === 'en' ? 'Switch to Amharic' : 'Switch to English'}>
      <span className="language-picker-flag" aria-hidden="true">{value === 'en' ? '🇬🇧' : '🇪🇹'}</span>
      <span className="language-picker-code" aria-hidden="true">{value === 'en' ? 'EN' : 'አማ'}</span>
      <svg width="14" height="14" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M3 7h13l-3-3M17 13H4l3 3" /></svg>
    </button>
  );
}
