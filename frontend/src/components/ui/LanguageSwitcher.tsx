import { useTranslation } from '../../i18n';

export function LanguageSwitcher() {
  const { language, toggleLanguage, t } = useTranslation();
  const label = language === 'en' ? t.common.switchToAmharic : t.common.switchToEnglish;
  return (
    <button type="button" className="language-picker" onClick={toggleLanguage}
      aria-label={label} title={label}>
      <span className="language-picker-flag" aria-hidden="true">{language === 'en' ? '🇬🇧' : '🇪🇹'}</span>
      <span className="language-picker-code" aria-hidden="true">{language === 'en' ? 'EN' : 'አማ'}</span>
      <svg width="14" height="14" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M3 7h13l-3-3M17 13H4l3 3" /></svg>
    </button>
  );
}
