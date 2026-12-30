import { useEffect, useState, type ReactNode } from 'react';
import { MembershipManagement } from './parish/MembershipManagement';
import { ParishConfessors } from './parish/ParishConfessors';
import { ParishDashboard } from './parish/ParishDashboard';
import { ParishHouseholds } from './parish/ParishHouseholds';
import { ParishMembers } from './parish/ParishMembers';
import { ParishReports } from './parish/ParishReports';
import { ParishSacraments } from './parish/ParishSacraments';
import type { SectionId } from './parish/types';
import { ParishRegistryImportPanel } from './ParishRegistryImportPanel';

type Props = { accessToken: string; permissions: string[] };

type SectionDefinition = {
  id: SectionId;
  label: string;
  shortLabel: string;
  description: string;
  page: string;
  icon: ReactNode;
};

const SECTIONS: SectionDefinition[] = [
  {
    id: 'dashboard',
    label: 'Parish Dashboard',
    shortLabel: 'Dashboard',
    description: 'Live parish statistics, recent registrations and pending administrative tasks.',
    page: 'registry.memberships',
    icon: <><rect x="3" y="3" width="7" height="9" rx="1.5" /><rect x="14" y="3" width="7" height="5" rx="1.5" /><rect x="14" y="12" width="7" height="9" rx="1.5" /><rect x="3" y="16" width="7" height="5" rx="1.5" /></>,
  },
  {
    id: 'members',
    label: 'Members',
    shortLabel: 'Members',
    description: 'Search the member directory, register parishioners and open complete member profiles.',
    page: 'registry.memberships',
    icon: <><circle cx="9" cy="8" r="3" /><path d="M3 20v-2a6 6 0 0 1 12 0v2M16 5a3 3 0 0 1 0 6m2 3a5 5 0 0 1 3 5" /></>,
  },
  {
    id: 'memberships',
    label: 'Membership Management',
    shortLabel: 'Membership',
    description: 'Follow the membership lifecycle: status changes with reasons, history and previous records.',
    page: 'registry.memberships',
    icon: <><path d="M4 6h16M4 12h16M4 18h10" /><circle cx="18" cy="18" r="3" /></>,
  },
  {
    id: 'households',
    label: 'Households',
    shortLabel: 'Households',
    description: 'Register households, assign heads and manage household rosters.',
    page: 'registry.households',
    icon: <><path d="m3 10 9-7 9 7v10H5V10" /><path d="M9 20v-7h6v7" /></>,
  },
  {
    id: 'sacraments',
    label: 'Sacramental Records',
    shortLabel: 'Sacraments',
    description: 'Baptism, marriage, death and burial registers with append-only corrections.',
    page: 'registry.sacraments',
    icon: <><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15" /></>,
  },
  {
    id: 'confessors',
    label: 'Confessor Management',
    shortLabel: 'Confessors',
    description: 'Assign and review ንስሐ አባት (confessors) for active members.',
    page: 'registry.memberships',
    icon: <><path d="M12 3v18M7 8h10M5 13h14" /><rect x="9" y="2" width="6" height="4" rx="1" /></>,
  },
  {
    id: 'reports',
    label: 'Reports',
    shortLabel: 'Reports',
    description: 'Registration, household, demographic and sacramental reports with CSV export.',
    page: 'registry.memberships',
    icon: <><path d="M5 20V10M12 20V4M19 20v-7" /><path d="M3 20h18" /></>,
  },
  {
    id: 'imports',
    label: 'Import Registers',
    shortLabel: 'Import',
    description: 'Upload legacy register workbooks and JSON batches with validation before commit.',
    page: 'registry.memberships',
    icon: <><path d="M12 16V3m-5 5 5-5 5 5M4 15v5h16v-5" /></>,
  },
];

export function ParishRegistryWorkspace({ accessToken, permissions }: Props) {
  const canImportAny = permissions.includes('registry.memberships:Import') || permissions.includes('registry.sacraments:Import');
  const visible = SECTIONS.filter((section) =>
    section.id === 'imports' ? canImportAny : permissions.includes(`${section.page}:View`));

  const [section, setSection] = useState<SectionId>(() => visible[0]?.id ?? 'dashboard');
  const [sectionFilter, setSectionFilter] = useState<string | null>(null);
  const [focusMembershipId, setFocusMembershipId] = useState<string | null>(null);
  const [autoRegister, setAutoRegister] = useState(false);
  const [revision, setRevision] = useState(0);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach((menu) => menu.removeAttribute('open'));
  }, [section]);

  useEffect(() => {
    function closeOutside(event: PointerEvent) {
      const target = event.target as Node | null;
      document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach((menu) => {
        if (target && !menu.contains(target)) menu.removeAttribute('open');
      });
    }
    function closeOnEscape(event: KeyboardEvent) {
      if (event.key !== 'Escape') return;
      document.querySelectorAll<HTMLDetailsElement>('.registry-action-menu[open]').forEach((menu) => {
        menu.removeAttribute('open');
        menu.querySelector('summary')?.focus();
      });
    }
    document.addEventListener('pointerdown', closeOutside);
    document.addEventListener('keydown', closeOnEscape);
    return () => {
      document.removeEventListener('pointerdown', closeOutside);
      document.removeEventListener('keydown', closeOnEscape);
    };
  }, []);

  function selectSection(next: SectionId) {
    setSection(next);
    setSectionFilter(null);
    setFocusMembershipId(null);
    setAutoRegister(false);
  }

  function navigate(next: SectionId, filter?: string) {
    setSection(next);
    setSectionFilter(filter ?? null);
    setFocusMembershipId(null);
    setAutoRegister(false);
  }

  function openMember(membershipId: string) {
    setSection('members');
    setSectionFilter(null);
    setAutoRegister(false);
    setFocusMembershipId(membershipId);
  }

  function openRegisterMember() {
    setSection('members');
    setSectionFilter(null);
    setAutoRegister(true);
  }

  function handleSaved(message: string) {
    setNotice(message);
  }

  const selected = visible.find((entry) => entry.id === section) ?? visible[0];
  if (!selected) {
    return (
      <div className="pp-workspace">
        <p className="pp-state" role="status">No Parish Registry pages are available for your account.</p>
      </div>
    );
  }

  const canRegister = permissions.includes('registry.memberships:Create');

  return (
    <div className="governance-workspace parish-registry-workspace pp-workspace">
      <header className="pp-header">
        <div className="pp-header-main">
          <span className="registry-header-icon" aria-hidden="true">
            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1zM12 5v15" /></svg>
          </span>
          <div>
            <nav className="pp-breadcrumb" aria-label="Breadcrumb">
              <span>EOTC ICAMIS</span>
              <span aria-hidden="true">/</span>
              <button type="button" onClick={() => navigate(visible.some((entry) => entry.id === 'dashboard') ? 'dashboard' : selected.id)}>Parish Registry</button>
              <span aria-hidden="true">/</span>
              <span aria-current="page">{selected.label}</span>
            </nav>
            <h2>{selected.label}</h2>
            <p className="pp-header-description">{selected.description}</p>
          </div>
        </div>
      </header>

      {notice ? (
        <p className="governance-feedback pp-notice" role="status">
          <span>{notice}</span>
          <button type="button" className="pp-notice-dismiss" aria-label="Dismiss notification" onClick={() => setNotice('')}>×</button>
        </p>
      ) : null}

      <div className="pp-layout">
        <aside>
          <nav className="pp-nav" aria-label="Parish Registry sections">
            {visible.map((entry) => (
              <button
                key={entry.id}
                type="button"
                aria-current={entry.id === selected.id ? 'page' : undefined}
                className={entry.id === selected.id ? 'pp-nav-item is-active' : 'pp-nav-item'}
                onClick={() => selectSection(entry.id)}
              >
                <span className="pp-nav-icon" aria-hidden="true">
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">{entry.icon}</svg>
                </span>
                <span className="pp-nav-text">
                  <strong>{entry.shortLabel}</strong>
                  <small>{entry.label}</small>
                </span>
              </button>
            ))}
          </nav>
        </aside>

        <div className="pp-main">
          {selected.id === 'dashboard' ? (
            <ParishDashboard
              accessToken={accessToken}
              canRegister={canRegister}
              onOpenMember={openMember}
              onNavigate={navigate}
              onRegisterMember={openRegisterMember}
              revision={revision}
            />
          ) : null}
          {selected.id === 'members' ? (
            <ParishMembers
              accessToken={accessToken}
              permissions={permissions}
              revision={revision}
              initialFilter={sectionFilter}
              focusMembershipId={focusMembershipId}
              autoOpenRegister={autoRegister}
              onFocusHandled={() => setFocusMembershipId(null)}
              onRegisterHandled={() => setAutoRegister(false)}
              onSaved={handleSaved}
              onNavigate={navigate}
            />
          ) : null}
          {selected.id === 'memberships' ? (
            <MembershipManagement
              accessToken={accessToken}
              permissions={permissions}
              revision={revision}
              onSaved={handleSaved}
              onNavigate={navigate}
            />
          ) : null}
          {selected.id === 'households' ? (
            <ParishHouseholds
              accessToken={accessToken}
              permissions={permissions}
              revision={revision}
              initialFilter={sectionFilter}
              onSaved={handleSaved}
            />
          ) : null}
          {selected.id === 'sacraments' ? (
            <ParishSacraments accessToken={accessToken} permissions={permissions} revision={revision} onSaved={handleSaved} />
          ) : null}
          {selected.id === 'confessors' ? (
            <ParishConfessors accessToken={accessToken} permissions={permissions} revision={revision} onSaved={handleSaved} />
          ) : null}
          {selected.id === 'reports' ? (
            <ParishReports accessToken={accessToken} revision={revision} />
          ) : null}
          {selected.id === 'imports' ? (
            <ParishRegistryImportPanel
              accessToken={accessToken}
              permissions={permissions}
              onCommitted={() => {
                setRevision((value) => value + 1);
                setNotice('Import committed. Registry data refreshed.');
              }}
            />
          ) : null}
        </div>
      </div>
    </div>
  );
}
