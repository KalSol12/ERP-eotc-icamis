import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { messages, type Messages, type ModuleCode, type NavGroupKey } from './messages';

/** Every language the interface can be rendered in. */
export type Language = keyof typeof messages;

const STORAGE_KEY = 'eotc-icamis.language';

type LanguageContextValue = {
  language: Language;
  setLanguage: (language: Language) => void;
  toggleLanguage: () => void;
  /** The bundle for the active language. */
  t: Messages;
};

const LanguageContext = createContext<LanguageContextValue | null>(null);

function isLanguage(value: string | null): value is Language {
  return value !== null && value in messages;
}

function readStoredLanguage(): Language {
  const stored = window.localStorage.getItem(STORAGE_KEY);
  return isLanguage(stored) ? stored : 'en';
}

/**
 * Holds the active interface language for the whole app. The choice is persisted so a reload (or a
 * sign-out) keeps the user's language, and the document language attribute is kept in sync because
 * the Amharic font is selected through a `[lang="am"]` CSS rule.
 */
export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState<Language>(readStoredLanguage);

  useEffect(() => {
    window.localStorage.setItem(STORAGE_KEY, language);
    document.documentElement.lang = language;
  }, [language]);

  const toggleLanguage = useCallback(
    () => setLanguage((current) => (current === 'en' ? 'am' : 'en')),
    [],
  );

  const value = useMemo<LanguageContextValue>(
    () => ({ language, setLanguage, toggleLanguage, t: messages[language] }),
    [language, toggleLanguage],
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

/** Access the active language bundle and the language switcher. */
export function useTranslation(): LanguageContextValue {
  const value = useContext(LanguageContext);
  if (!value) throw new Error('useTranslation must be used inside a LanguageProvider.');
  return value;
}

export type { ModuleCode, NavGroupKey };
