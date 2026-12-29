import type { ReactNode } from 'react';
const paths: Record<string, ReactNode> = {
  dashboard: <><rect x="3" y="3" width="7" height="7"/><rect x="14" y="3" width="7" height="7"/><rect x="14" y="14" width="7" height="7"/><rect x="3" y="14" width="7" height="7"/></>,
  platform: <><rect x="3" y="3" width="8" height="8" rx="2"/><rect x="13" y="3" width="8" height="8" rx="2"/><rect x="3" y="13" width="8" height="8" rx="2"/><rect x="13" y="13" width="8" height="8" rx="2"/></>,
  organization: <><rect x="9" y="3" width="6" height="5" rx="1.5"/><path d="M12 8v5M5 16v-3h14v3"/><rect x="2" y="16" width="6" height="5" rx="1.5"/><rect x="16" y="16" width="6" height="5" rx="1.5"/></>,
  identity: <><path d="M12 3l8 3v6c0 5-4 8-8 10-4-2-8-5-8-10V6z"/><circle cx="12" cy="10" r="2"/><path d="M8 16c.8-2 2-3 4-3s3.2 1 4 3"/></>,
  audit: <><rect x="5" y="4" width="14" height="17" rx="2"/><path d="M9 4V2h6v2M9 10h6M9 14h6M9 18h3"/></>,
  governance: <><path d="M3 9l9-6 9 6H3zM5 19h14M3 22h18M7 10v7M12 10v7M17 10v7"/></>,
  workforce: <><circle cx="9" cy="8" r="3"/><path d="M3 20v-2a6 6 0 0 1 12 0v2M16 5a3 3 0 0 1 0 6m2 3a5 5 0 0 1 3 5"/></>,
  workflow: <><circle cx="5" cy="6" r="2"/><circle cx="19" cy="18" r="2"/><path d="M7 6h9a4 4 0 0 1 0 8H8a3 3 0 0 0 0 6h9"/></>,
  finance: <><rect x="3" y="6" width="18" height="14" rx="3"/><path d="M3 9V6l14-3v3M16 12h5v5h-5a2.5 2.5 0 0 1 0-5z"/></>,
  procurement: <><path d="M3 4h3l3 12h10l3-9H7"/><circle cx="10" cy="20" r="1.5"/><circle cx="18" cy="20" r="1.5"/></>,
  inventory: <><path d="M3 7l9-4 9 4v10l-9 4-9-4zM3 7l9 5 9-5M12 12v9M7 5l10 5"/></>,
  assets: <><path d="M4 21V6l8-3v18M12 9h8v12M2 21h20M7 9h2M7 13h2M15 12h2M15 16h2"/></>,
  parishregistry: <><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15"/></>,
  education: <><path d="M2 9l10-5 10 5-10 5zM6 11v6c4 3 8 3 12 0v-6M22 9v7"/></>,
  operations: <><rect x="3" y="5" width="18" height="16" rx="3"/><path d="M7 3v4M17 3v4M3 10h18M8 15h3M14 15h3"/></>,
};
export function ModuleIcon({ code }: { code: string }) {
  return <svg width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.65" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    {paths[code] ?? <><rect x="4" y="4" width="16" height="16" rx="3"/><path d="M8 9h8M8 14h6"/></>}
  </svg>;
}
