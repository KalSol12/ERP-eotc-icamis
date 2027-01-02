import { useEffect, useState, type FormEvent } from 'react';
import { BrandPanel } from './BrandPanel';
import { Icon } from './Icons';
import { LanguageSwitcher } from './ui/LanguageSwitcher';
import { useTranslation } from '../i18n';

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
  const { language, t } = useTranslation();
  const copy = t.login;
  const [busy, setBusy] = useState(false);
  const [passwordVisible, setPasswordVisible] = useState(false);
  const [errors, setErrors] = useState<{ username?: boolean; password?: boolean }>({});
  const [notice, setNotice] = useState<'preview' | 'failed' | null>(null);
  const [signInError, setSignInError] = useState<string | null>(null);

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
      setSignInError(error instanceof Error ? error.message : copy.failed);
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="login-layout" lang={language}>
      <section className="login-column">
        <div className="form-region">
          <div className="w-full max-w-[390px]">
            <p className="mb-3 text-xs font-semibold tracking-[0.18em] text-[#77603A]">{copy.eyebrow}</p>
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h1 className="text-4xl font-semibold leading-[1.08] tracking-[-0.045em] lg:text-5xl">{copy.heading}</h1>
              <LanguageSwitcher />
            </div>
            <p className="mt-3 text-sm leading-[1.6] text-[#596063]">{copy.description}</p>
            <form className="mt-8" onSubmit={submit} noValidate aria-busy={busy}>
              <div className="flex flex-col gap-5">
                {(['username', 'password'] as const).map((field) => (
                  <div key={field}>
                    <label className="mb-2 block text-sm font-semibold" htmlFor={field}>{copy[field]}</label>
                    <div className="relative">
                      <Icon name={field === 'username' ? 'user' : 'lock'} className="pointer-events-none absolute left-4 top-1/2 -translate-y-1/2 text-[#687176]" />
                      <input id={field} name={field} required type={field === 'password' && !passwordVisible ? 'password' : 'text'}
                        autoComplete={field === 'password' ? 'current-password' : 'username'}
                        placeholder={field === 'username' ? copy.usernamePlaceholder : copy.passwordPlaceholder}
                        aria-invalid={Boolean(errors[field])}
                        aria-describedby={errors[field] ? field + '-error' : undefined}
                        onChange={() => setErrors((previous) => ({ ...previous, [field]: false }))}
                        className={field === 'password' ? 'account-input password-input' : 'account-input'} />
                      {field === 'password' && <button type="button" className="password-toggle"
                        aria-label={passwordVisible ? copy.hide : copy.show}
                        onClick={() => setPasswordVisible(!passwordVisible)}>
                        <Icon name={passwordVisible ? 'eyeOff' : 'eye'} />
                      </button>}
                    </div>
                    {errors[field] && <p id={field + '-error'} role="alert" className="field-feedback">
                      {field === 'username' ? copy.usernameRequired : copy.passwordRequired}
                    </p>}
                  </div>
                ))}
              </div>
              <button className="sign-in-button" type="submit" disabled={busy}>
                {busy ? <><span className="busy-indicator" aria-hidden="true" />{copy.busy}</> : <>{copy.button}<Icon name="arrow" /></>}
              </button>
              <div role="status" aria-live="polite">
                {busy && <span className="sr-only">{copy.busy}</span>}
                {notice === 'preview' && <p className="mt-3 text-sm leading-relaxed text-[#596063]">{copy.preview}</p>}
              </div>
              {notice === 'failed' && <p role="alert" className="field-feedback">{signInError ?? copy.failed}</p>}
              {statusMessage && <p role="status" className="mt-3 text-sm leading-relaxed text-[#596063]">{statusMessage}</p>}
            </form>
            <div className="account-help">
              {helpHref ? <a href={helpHref}>{copy.help}</a> : <span>{copy.help}</span>}
              <p>{copy.helpNote}</p>
            </div>

          </div>
        </div>
      </section>
      <BrandPanel emblemSrc={emblemSrc} administration={copy.administration} title={copy.title} description={copy.churchDescription} />
    </main>
  );
}
