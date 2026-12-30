import { useEffect, useRef, type ReactNode } from 'react';

type Props = {
  title: string;
  eyebrow: string;
  description?: string;
  size?: 'compact' | 'medium' | 'wide';
  onClose: () => void;
  busy?: boolean;
  error?: string;
  footer?: ReactNode;
  children: ReactNode;
};

/** Modal detail surface used for profiles and record views inside the Parish Registry workspace. */
export function ParishDialog({ title, eyebrow, description, size = 'medium', onClose, busy = false, error = '', footer, children }: Props) {
  const dialog = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const element = dialog.current;
    if (!element) return;
    element.showModal();
    return () => {
      if (element.open) element.close();
    };
  }, []);

  return (
    <dialog
      ref={dialog}
      className="pp-dialog"
      data-size={size}
      aria-label={title}
      onClick={(event) => { if (event.target === event.currentTarget && !busy) onClose(); }}
      onKeyDownCapture={(event) => { if (event.key === 'Escape') { event.preventDefault(); if (!busy) onClose(); } }}
      onCancel={(event) => { event.preventDefault(); if (!busy) onClose(); }}
    >
      <header className="pp-dialog-header">
        <div className="pp-dialog-heading">
          <p className="workspace-eyebrow">{eyebrow}</p>
          <h2>{title}</h2>
          {description ? <p className="pp-dialog-description">{description}</p> : null}
        </div>
        <button type="button" className="pp-dialog-close" aria-label="Close dialog" onClick={onClose} disabled={busy}>×</button>
      </header>
      {error ? <p className="governance-feedback is-error" role="alert">{error}</p> : null}
      <div className="pp-dialog-body">{children}</div>
      {footer ? <footer className="pp-dialog-footer">{footer}</footer> : null}
    </dialog>
  );
}
