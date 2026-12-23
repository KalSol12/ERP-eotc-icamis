import { useEffect, useId, useLayoutEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { ModuleIcon } from './ModuleIcon';

export function ModuleNavItem({ code, label, selected, collapsed, onSelect }: {
  code: string; label: string; selected: boolean; collapsed: boolean; onSelect: () => void;
}) {
  const button = useRef<HTMLButtonElement>(null);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const id = useId();
  const [visible, setVisible] = useState(false);
  const [position, setPosition] = useState({ left: 0, top: 0 });
  function cancelTimer() {
    if (timer.current) { clearTimeout(timer.current); timer.current = null; }
  }
  function close() { cancelTimer(); setVisible(false); }
  useEffect(() => () => { if (timer.current) clearTimeout(timer.current); }, []);
  useEffect(() => { if (!collapsed) { if (timer.current) clearTimeout(timer.current); setVisible(false); } }, [collapsed]);
  useLayoutEffect(() => {
    if (!collapsed || !visible) return;
    function place() {
      const rect = button.current?.getBoundingClientRect();
      if (!rect) return;
      setPosition({ left: rect.right + 8, top: Math.max(16, Math.min(window.innerHeight - 16, rect.top + rect.height / 2)) });
    }
    place();
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);
    return () => { window.removeEventListener('scroll', place, true); window.removeEventListener('resize', place); };
  }, [collapsed, visible]);
  return <>
    <button ref={button} type="button" className={'workspace-module' + (selected ? ' is-selected' : '')}
      aria-current={selected ? 'page' : undefined} aria-label={collapsed ? label : undefined}
      aria-describedby={collapsed && visible ? id : undefined}
      onPointerEnter={event => {
        if (!collapsed || event.pointerType === 'touch') return;
        cancelTimer(); timer.current = setTimeout(() => setVisible(true), 175);
      }}
      onPointerLeave={() => { cancelTimer(); if (document.activeElement !== button.current) setVisible(false); }}
      onFocus={() => { if (collapsed) { cancelTimer(); setVisible(true); } }}
      onBlur={close} onKeyDown={event => { if (event.key === 'Escape') close(); }}
      onClick={() => { close(); onSelect(); }}>
      <span className="workspace-module-icon"><ModuleIcon code={code}/></span>
      {!collapsed && <><span className="workspace-module-label">{label}</span><span className="workspace-module-chevron" aria-hidden="true">›</span></>}
    </button>
    {collapsed && visible && createPortal(
      <div id={id} role="tooltip" className="module-tooltip pointer-events-none fixed z-50 rounded-md border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium text-slate-900 shadow-md dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
        style={{ left: position.left, top: position.top }}>{label}</div>, document.body)}
  </>;
}
