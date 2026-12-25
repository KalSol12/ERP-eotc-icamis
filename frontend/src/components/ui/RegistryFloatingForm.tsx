import { useEffect, useRef, type ReactNode } from 'react';

const sectionDescriptions: Record<string, string> = {
  Members: 'Record and maintain parish membership details.',
  Households: 'Organize household information and family members.',
  'Sacrament register': 'Enter the details of a sacrament record.',
};
const formTitles: Record<string, [string, string]> = {
  Members: ['Register parish member', 'Edit membership'],
  Households: ['Add household', 'Edit household'],
  'Sacrament register': ['Add sacrament register entry', 'Edit sacrament record'],
};

export function RegistryFloatingForm({ children, onClose, busy, error, section, mode = 'new', size = 'form', title, description, contextDescription, navSections, activeSection, onSectionSelect, brand = 'Parish Registry' }: {
  children: ReactNode; onClose: () => void; busy: boolean; error: string; section: string; mode?: 'new' | 'edit';
  size?: 'form' | 'medium' | 'compact'; title?: string; description?: string; contextDescription?: string; navSections?: string[];
  activeSection?: number; onSectionSelect?: (index: number) => void;
  brand?: string;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const element = dialog.current;
    if (!element) return;
    element.showModal();
    return () => { if (element.open) element.close(); };
  }, []);
  const sections = navSections ?? (section === 'Members' && mode === 'new'
    ? ['Member details', 'Membership dates'] : ['Record details']);
  return <dialog ref={dialog} className="registry-floating-form" data-mode={mode} data-size={size} data-workspace={brand !== 'Parish Registry'} aria-label={title ?? section + ' record form'}
    onClick={event => { if (event.target === event.currentTarget && !busy) onClose(); }}
    onKeyDownCapture={event => {
      if (event.key === 'Escape') {
        event.preventDefault();
        if (!busy) onClose();
      }
    }}
    onCancel={event => { event.preventDefault(); if (!busy) onClose(); }}>
    <aside className="registry-dialog-context">
      <svg className="registry-dialog-arches" viewBox="0 0 600 540" preserveAspectRatio="xMidYMax meet" aria-hidden="true">
        <g fill="none" stroke="currentColor" strokeWidth="1">
          <path d="M0 540V300a300 300 0 0 1 600 0v240"/>
          <path d="M48 540V300a252 252 0 0 1 504 0v240"/>
          <path d="M96 540V300a204 204 0 0 1 408 0v240"/>
          <path d="M144 540V300a156 156 0 0 1 312 0v240"/>
          <path d="M192 540V300a108 108 0 0 1 216 0v240"/>
          <path d="M240 540V300a60 60 0 0 1 120 0v240"/>
          <path d="M300 300V540"/>
        </g>
      </svg>
      <div className="registry-dialog-brand">
        <span className="registry-dialog-brand-icon" aria-hidden="true"><svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15"/></svg></span>
        <strong>{brand}</strong>
      </div>
      <p>{contextDescription ?? sectionDescriptions[section] ?? 'Review the details before saving the record.'}</p>
      <div className="registry-dialog-context-rule" />
      <div className="registry-dialog-nav-label">In this form</div>
      <nav className="registry-dialog-nav" aria-label="Form sections">
        {sections.map((label, index) => <button key={label} type="button" aria-current={activeSection === index ? 'step' : undefined} onClick={() => {
          if (onSectionSelect) { onSectionSelect(index); return; }
          const target = dialog.current?.querySelector<HTMLElement>(`[data-registry-section="${index}"]`)
            ?? (index === 0 ? dialog.current?.querySelector<HTMLElement>('.governance-form > .governance-field, .governance-form > .sacrament-wizard-step:not([hidden]), .governance-form > .registry-history-list, .governance-form > p') : null);
          if (target) { target.tabIndex = -1; target.scrollIntoView({ block: 'start' }); target.focus({ preventScroll: true }); }
        }}><span>{String(index + 1).padStart(2, '0')}</span>{label}</button>)}
      </nav>
    </aside>
    <div className="registry-dialog-main">
      <button className="registry-dialog-close" type="button" aria-label="Close form" disabled={busy} onClick={onClose}>×</button>
      <header className="registry-dialog-header">
        <div className="registry-dialog-eyebrow">{section} / {mode === 'new' ? 'New record' : 'Edit record'}</div>
        <h2>{title ?? formTitles[section]?.[mode === 'new' ? 0 : 1] ?? 'Record details'}</h2>
        <p>{description ?? (section === 'Members' ? 'Link a person to a membership record and set their status and dates.' : sectionDescriptions[section])}</p>
      </header>
      {error && <p className="governance-feedback is-error registry-dialog-error" role="alert">{error}</p>}
      {children}
    </div>
  </dialog>;
}
