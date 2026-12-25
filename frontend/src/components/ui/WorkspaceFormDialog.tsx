import { Children, cloneElement, isValidElement, useEffect, useState, type ReactElement, type ReactNode } from 'react';
import { RegistryFloatingForm } from './RegistryFloatingForm';

export function WorkspaceFormDialog({ title, section, brand, children, onClose, busy = false, error = '' }: {
  title: string; section: string; brand: string; children: ReactNode; onClose: () => void; busy?: boolean; error?: string;
}) {
  let content = children;
  if (isValidElement<{ children?: ReactNode }>(children) && children.type === 'form') {
    const parts = Children.toArray(children.props.children);
    const actions = parts.filter(part => isValidElement(part) && part.type === 'button');
    const fields = parts.filter(part => !(isValidElement(part) && (part.type === 'h3' || part.type === 'button')));
    content = cloneElement(children as ReactElement<{ children?: ReactNode }>, undefined, <>{fields}{actions.length > 0 && <div className="registry-actions-row registry-span-full">{actions}{actions.length === 1 && <button type="button" className="governance-action" disabled={busy} onClick={onClose}>Cancel</button>}</div>}</>);
  }
  return <RegistryFloatingForm title={title} section={section} brand={brand} mode={/^(Edit|Configure)/i.test(title) ? 'edit' : 'new'} size="medium"
    contextDescription={`Manage ${section.toLowerCase()} records.`} description="Review the fields below before saving."
    navSections={["Record details"]} busy={busy} error={error} onClose={onClose}>{content}</RegistryFloatingForm>;
}

export function WorkspaceFormLauncher({ title, section, brand, children, revision, busy, error }: {
  title: string; section: string; brand: string; children: ReactNode; revision: number; busy?: boolean; error?: string;
}) {
  const [open, setOpen] = useState(false);
  useEffect(() => { setOpen(false); }, [revision]);
  return <>
    <button type="button" className="governance-primary workspace-form-launch" onClick={() => setOpen(true)}>{title}</button>
    {open && <WorkspaceFormDialog title={title} section={section} brand={brand} busy={busy} error={error} onClose={() => setOpen(false)}>{children}</WorkspaceFormDialog>}
  </>;
}

export function WorkspaceFormPanel({ title, section, brand, children, editing, onClose, saved, busy, error }: {
  title: string; section: string; brand: string; children: ReactNode; editing: boolean; onClose: () => void;
  saved: unknown; busy?: boolean; error?: string;
}) {
  const [open, setOpen] = useState(false);
  useEffect(() => { if (saved) setOpen(false); }, [saved]);
  return <>
    {!editing && <button type="button" className="governance-primary workspace-form-launch" onClick={() => setOpen(true)}>{title}</button>}
    {(editing || open) && <WorkspaceFormDialog title={editing ? (title.startsWith('Add ') ? title.replace(/^Add /, 'Edit ') : 'Edit decision') : title} section={section} brand={brand}
      busy={busy} error={error} onClose={() => { setOpen(false); onClose(); }}>{children}</WorkspaceFormDialog>}
  </>;
}
