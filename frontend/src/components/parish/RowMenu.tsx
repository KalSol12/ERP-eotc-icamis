import type { MouseEvent } from 'react';

export type RowMenuItem = { label: string; onClick: () => void; danger?: boolean };

/** Accessible "more actions" menu used in registry tables. */
export function RowMenu({ label, items }: { label: string; items: RowMenuItem[] }) {
  const visible = items.filter((item) => item.label);
  if (visible.length === 0) return null;

  function positionMenu(event: React.SyntheticEvent<HTMLDetailsElement>) {
    const menu = event.currentTarget;
    if (!menu.open) return;
    document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach((other) => {
      if (other !== menu) other.removeAttribute('open');
    });
    const summary = menu.querySelector('summary');
    const panel = menu.querySelector<HTMLElement>('.registry-action-menu-panel');
    if (!summary || !panel) return;
    const rect = summary.getBoundingClientRect();
    const panelWidth = panel.offsetWidth;
    const panelHeight = panel.offsetHeight;
    panel.style.top = `${Math.max(8, Math.min(rect.bottom + 5, window.innerHeight - panelHeight - 8))}px`;
    panel.style.left = `${Math.max(8, Math.min(rect.right - panelWidth, window.innerWidth - panelWidth - 8))}px`;
  }

  function run(item: RowMenuItem, event: MouseEvent<HTMLButtonElement>) {
    event.currentTarget.closest('details')?.removeAttribute('open');
    item.onClick();
  }

  return (
    <details className="registry-action-menu" onToggle={positionMenu}>
      <summary aria-label={label} title="Actions">
        <svg width="18" height="18" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
          <circle cx="5" cy="12" r="1.9" /><circle cx="12" cy="12" r="1.9" /><circle cx="19" cy="12" r="1.9" />
        </svg>
      </summary>
      <div className="registry-action-menu-panel" role="menu">
        {visible.map((item) => (
          <button
            key={item.label}
            type="button"
            role="menuitem"
            className={item.danger ? 'is-destructive' : undefined}
            onClick={(event) => run(item, event)}
          >
            {item.label}
          </button>
        ))}
      </div>
    </details>
  );
}
