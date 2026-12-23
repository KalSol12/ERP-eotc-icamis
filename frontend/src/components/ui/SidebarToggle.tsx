export function SidebarToggle({ expanded, onClick, label }: {
  expanded: boolean; onClick: () => void; label: string;
}) {
  return <button type="button" className="panel-toggle" onClick={onClick} aria-label={label}
    title={label} aria-expanded={expanded} aria-controls="workspace-sidebar-panel">
    <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"
      strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="3" y="3" width="18" height="18" rx="3" />
      <path d="M3 8h18M9 8v13" />
      <path d={expanded ? 'm6.5 12-2 2.5 2 2.5' : 'm14 12 2.5 2.5L14 17'} />
    </svg>
  </button>;
}
