import { Icon } from '../Icons';

export type Language = 'en' | 'am';

export function LanguageSwitcher({ value, onChange }: {
  value: Language;
  onChange: (language: Language) => void;
}) {
  const nextLanguage = value === 'en' ? 'am' : 'en';

  return (
    <button type="button" className="language-toggle" onClick={() => onChange(nextLanguage)}
      aria-label={value === 'en' ? 'Switch to Amharic' : 'Switch to English'}>
      <Icon name="language" className="language-toggle-icon" />
      <span className="language-toggle-divider" aria-hidden="true" />
      <span lang={nextLanguage}>{nextLanguage === 'am' ? 'አማርኛ' : 'English'}</span>
    </button>
  );
}
