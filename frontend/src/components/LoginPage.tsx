import { useState, type FormEvent } from 'react';
import { BrandPanel } from './BrandPanel';
import { Icon } from './Icons';
import { LanguageSwitcher, type Language } from './ui/LanguageSwitcher';

const copy = {
  en: {
    eyebrow: 'ACCOUNT ACCESS', heading: 'Sign in',
    description: 'Enter your account details to access the management system.',
    username: 'Username', password: 'Password',
    usernamePlaceholder: 'Enter your username', passwordPlaceholder: 'Enter your password',
    button: 'Sign in',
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
    button: 'ግባ',
    administration: 'የቤተ ክርስቲያን አስተዳደር', title: 'የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ቤተ ክርስቲያን',
    churchDescription: 'የቤተ ክርስቲያን አስተዳደር ሥርዓት',
    preview: 'ይህ ማሳያ ከመግቢያ አገልግሎት ጋር አልተገናኘም።',
    failed: 'መግባት አልተቻለም። እንደገና ይሞክሩ።',
  },
} as const;

export type LoginPageProps = {
  emblemSrc?: string;
  onSignIn?: (details: { username: string; password: string }) => void | Promise<void>;
};

export function LoginPage({ emblemSrc = '/church-emblem.png', onSignIn }: LoginPageProps) {
  const [language, setLanguage] = useState<Language>('en');
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<'preview' | 'failed' | null>(null);
  const t = copy[language];

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!onSignIn) { setNotice('preview'); return; }
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setNotice(null);
    try {
      await onSignIn({ username: String(data.get('username') ?? ''), password: String(data.get('password') ?? '') });
    } catch {
      setNotice('failed');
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
            <form className="mt-8" onSubmit={submit}>
              <div className="flex flex-col gap-5">
                {(['username', 'password'] as const).map((field) => (
                  <div key={field}>
                    <label className="mb-2 block text-sm font-semibold" htmlFor={field}>{t[field]}</label>
                    <div className="relative">
                      <Icon name={field === 'username' ? 'user' : 'lock'} className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-[#687176]" />
                      <input id={field} name={field} required type={field === 'password' ? 'password' : 'text'}
                        autoComplete={field === 'password' ? 'current-password' : 'username'}
                        placeholder={field === 'username' ? t.usernamePlaceholder : t.passwordPlaceholder}
                        className="account-input" />
                    </div>
                  </div>
                ))}
              </div>
              <button className="sign-in-button" type="submit" disabled={busy}>
                {t.button}<Icon name="arrow" />
              </button>
              {notice && <p role="status" className="mt-3 text-sm leading-relaxed text-[#596063]">{t[notice]}</p>}
            </form>

          </div>
        </div>
      </section>
      <BrandPanel emblemSrc={emblemSrc} administration={t.administration} title={t.title} description={t.churchDescription} />
    </main>
  );
}
