import { useEffect, useState, type FormEvent } from 'react';
import { BrandPanel } from './BrandPanel';
import { Icon } from './Icons';
import { LanguageSwitcher, type Language } from './ui/LanguageSwitcher';

const copy = {
  en: {
    eyebrow: 'ACCOUNT ACCESS', heading: 'Sign in',
    description: 'Enter your account details to access the management system.',
    username: 'Username', password: 'Password',
    usernamePlaceholder: 'Enter your username', passwordPlaceholder: 'Enter your password',
    button: 'Sign in', busy: 'Signing in…', show: 'Show password', hide: 'Hide password',
    usernameRequired: 'Enter your username.', passwordRequired: 'Enter your password.',
    help: 'Contact your administrator', helpNote: 'For account access or recovery, contact your administrator.',
    administration: 'CHURCH ADMINISTRATION', title: 'Ethiopian Orthodox Tewahedo Church',
    churchDescription: 'A unified workspace for church administration.',
    preview: 'This preview is not connected to a sign-in service.',
    failed: 'Unable to sign in. Please try again.',
  },
  am: {
    eyebrow: 'የመለያ መግቢያ', heading: 'ይግቡ',
    description: 'ወደ አስተዳደር ሥርዓቱ ለመግባት መለያዎን ይጠቀሙ።',
    username: 'የተጠቃሚ ስም', password: 'የይለፍ ቃል',
    usernamePlaceholder: 'የተጠቃሚ ስምዎን ያስገቡ', passwordPlaceholder: 'የይለፍ ቃልዎን ያስገቡ',
    button: 'ግባ', busy: 'በመግባት ላይ…', show: 'የይለፍ ቃል አሳይ', hide: 'የይለፍ ቃል ደብቅ',
    usernameRequired: 'የተጠቃሚ ስምዎን ያስገቡ።', passwordRequired: 'የይለፍ ቃልዎን ያስገቡ።',
    help: 'አስተዳዳሪዎን ያነጋግሩ', helpNote: 'ለመለያ መግቢያ ወይም መልሶ ማግኛ አስተዳዳሪዎን ያነጋግሩ።',
    administration: 'የቤተ ክርስቲያን አስተዳደር', title: 'የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ቤተ ክርስቲያን',
    churchDescription: 'የቤተ ክርስቲያን አስተዳደር ሥርዓት',
    preview: 'ይህ ማሳያ ከመግቢያ አገልግሎት ጋር አልተገናኘም።',
    failed: 'መግባት አልተቻለም። እንደገና ይሞክሩ።',
  },
} as const;

export type LoginPageProps = {
  emblemSrc?: string;
  helpHref?: string;
  statusMessage?: string;
  onSignIn?: (details: { username: string; password: string }) => void | Promise<void>;
};

export function LoginPage({ emblemSrc = '/church-emblem.png', helpHref, statusMessage, onSignIn }: LoginPageProps) {
  useEffect(() => {
    if (window.location.hash) {
      window.history.replaceState(window.history.state, '', window.location.pathname + window.location.search);
    }
  }, []);
  const [language, setLanguage] = useState<Language>('en');
  const [busy, setBusy] = useState(false);
  const [passwordVisible, setPasswordVisible] = useState(false);
  const [errors, setErrors] = useState<{ username?: boolean; password?: boolean }>({});
  const [notice, setNotice] = useState<'preview' | 'failed' | null>(null);
  const [signInError, setSignInError] = useState<string | null>(null);
  const t = copy[language];

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const form = event.currentTarget;
    const fields = new FormData(form);
    const nextErrors = {
      username: !String(fields.get('username') ?? '').trim(),
      password: !String(fields.get('password') ?? ''),
    };
    setErrors(nextErrors);
    setNotice(null);
    setSignInError(null);
    if (nextErrors.username || nextErrors.password) {
      (form.elements.namedItem(nextErrors.username ? 'username' : 'password') as HTMLInputElement).focus();
      return;
    }
    if (!onSignIn) { setNotice('preview'); return; }
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setNotice(null);
    try {
      await onSignIn({ username: String(data.get('username') ?? ''), password: String(data.get('password') ?? '') });
    } catch (error) {
      setNotice('failed');
      setSignInError(error instanceof Error ? error.message : t.failed);
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="login-layout" lang={language}>
      <section className="login-column">
        <div className="form-region">
          <div className="w-full max-w-[390px]">
            <p className="mb-3 text-xs font-semibold tracking-[0.18em] text-[#77603A]">{t.eyebrow}</p>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h1 className="text-4xl font-semibold leading-[1.08] tracking-[-0.045em] lg:text-5xl">{t.heading}</h1>
              <LanguageSwitcher value={language} onChange={setLanguage} />
            </div>
            <p className="mt-3 text-sm leading-[1.6] text-[#596063]">{t.description}</p>
            <form className="mt-8" onSubmit={submit} noValidate aria-busy={busy}>
              <div className="flex flex-col gap-5">
                {(['username', 'password'] as const).map((field) => (
                  <div key={field}>
                    <label className="mb-2 block text-sm font-semibold" htmlFor={field}>{t[field]}</label>
                    <div className="relative">
                      <Icon name={field === 'username' ? 'user' : 'lock'} className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-[#687176]" />
                      <input id={field} name={field} required type={field === 'password' && !passwordVisible ? 'password' : 'text'}
                        autoComplete={field === 'password' ? 'current-password' : 'username'}
                        placeholder={field === 'username' ? t.usernamePlaceholder : t.passwordPlaceholder}
                        aria-invalid={Boolean(errors[field])}
                        aria-describedby={errors[field] ? field + '-error' : undefined}
                        onChange={() => setErrors((previous) => ({ ...previous, [field]: false }))}
                        className={field === 'password' ? 'account-input password-input' : 'account-input'} />
                      {field === 'password' && <button type="button" className="password-toggle"
                        aria-label={passwordVisible ? t.hide : t.show}
                        onClick={() => setPasswordVisible(!passwordVisible)}>
                        <Icon name={passwordVisible ? 'eyeOff' : 'eye'} />
                      </button>}
                    </div>
                    {errors[field] && <p id={field + '-error'} role="alert" className="field-feedback">
                      {field === 'username' ? t.usernameRequired : t.passwordRequired}
                    </p>}
                  </div>
                ))}
              </div>
              <button className="sign-in-button" type="submit" disabled={busy}>
                {busy ? <><span className="busy-indicator" aria-hidden="true" />{t.busy}</> : <>{t.button}<Icon name="arrow" /></>}
              </button>
              <div role="status" aria-live="polite">
                {busy && <span className="sr-only">{t.busy}</span>}
                {notice === 'preview' && <p className="mt-3 text-sm leading-relaxed text-[#596063]">{t.preview}</p>}
              </div>
              {notice === 'failed' && <p role="alert" className="field-feedback">{signInError ?? t.failed}</p>}
              {statusMessage && <p role="status" className="mt-3 text-sm leading-relaxed text-[#596063]">{statusMessage}</p>}
            </form>
            <div className="account-help">
              {helpHref ? <a href={helpHref}>{t.help}</a> : <span>{t.help}</span>}
              <p>{t.helpNote}</p>
            </div>

          </div>
        </div>
      </section>
      <BrandPanel emblemSrc={emblemSrc} administration={t.administration} title={t.title} description={t.churchDescription} />
    </main>
  );
}
