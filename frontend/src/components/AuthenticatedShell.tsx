import { useEffect, useRef, useState } from 'react';
import { getCurrentUser, type AuthResult, type CurrentUser } from '../api';
import { useTranslation, type ModuleCode, type NavGroupKey } from '../i18n';
import { LanguageSwitcher } from './ui/LanguageSwitcher';
import { ModuleNavItem } from './ui/ModuleNavItem';
import { SidebarToggle } from './ui/SidebarToggle';
import { AuditWorkspace } from './AuditWorkspace';
import { DashboardWorkspace } from './DashboardWorkspace';
import { FinanceWorkspace } from './FinanceWorkspace';
import { GovernanceWorkspace } from './GovernanceWorkspace';
import { OrganizationWorkspace } from './OrganizationWorkspace';
import { moduleFromHash, moduleLink } from '../lib/moduleLinks';
import { ParishRegistryWorkspace } from './ParishRegistryWorkspace';
import { PeopleWorkspace } from './PeopleWorkspace';
import { PlatformWorkspace } from './PlatformWorkspace';
import { RoleAccessWorkspace } from './RoleAccessWorkspace';
import { WorkflowWorkspace } from './WorkflowWorkspace';
import { WorkforceWorkspace } from './WorkforceWorkspace';
import { UserManagementWorkspace } from './UserManagementWorkspace';

type Props = {
  session: AuthResult;
  onSignOut: () => Promise<void>;
};

// Only the permission prefix is language independent; the visible module name comes from the
// translation bundle, keyed by the same module code.
const moduleMeta: Partial<Record<ModuleCode, { permissionPrefix: string }>> = {
  dashboard: { permissionPrefix: 'registry.' },
  platform: { permissionPrefix: 'platform.' },
  organization: { permissionPrefix: 'org.' },
  identity: { permissionPrefix: 'identity.' },
  audit: { permissionPrefix: 'audit.' },
  governance: { permissionPrefix: 'governance.' },
  workforce: { permissionPrefix: 'workforce.' },
  workflow: { permissionPrefix: 'workflow.' },
  finance: { permissionPrefix: 'finance.' },
  procurement: { permissionPrefix: 'procurement.' },
  inventory: { permissionPrefix: 'inventory.' },
  assets: { permissionPrefix: 'assets.' },
  parishregistry: { permissionPrefix: 'registry.' },
  education: { permissionPrefix: 'education.' },
  operations: { permissionPrefix: 'operations.' },
};

const sidebarGroups: readonly { key: NavGroupKey; codes: readonly string[] }[] = [
  { key: 'parishLife', codes: ['dashboard', 'parishregistry', 'education', 'operations'] },
  { key: 'peopleOrganization', codes: ['workforce', 'organization', 'governance'] },
  { key: 'financeResources', codes: ['finance', 'procurement', 'inventory', 'assets'] },
  { key: 'administration', codes: ['workflow', 'identity', 'audit', 'platform'] },
];

export function AuthenticatedShell({ session, onSignOut }: Props) {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileViewport, setMobileViewport] = useState(() => window.matchMedia('(max-width: 767px)').matches);
  useEffect(() => {
    const media = window.matchMedia('(max-width: 767px)');
    const update = () => setMobileViewport(media.matches);
    media.addEventListener('change', update);
    return () => media.removeEventListener('change', update);
  }, []);
  const rail = sidebarCollapsed && !mobileViewport;
  useEffect(() => {
    function handleSidebarShortcut(event: KeyboardEvent) {
      if ((event.metaKey || event.ctrlKey) && event.key === '\\') {
        event.preventDefault();
        if (window.matchMedia('(max-width: 767px)').matches) setSidebarOpen(value => !value);
        else setSidebarCollapsed(value => !value);
      }
    }
    window.addEventListener('keydown', handleSidebarShortcut);
    return () => window.removeEventListener('keydown', handleSidebarShortcut);
  }, []);
  const profileRef = useRef<HTMLDetailsElement>(null);
  useEffect(() => {
    function dismissProfile(event: PointerEvent) {
      if (profileRef.current && !profileRef.current.contains(event.target as Node)) profileRef.current.open = false;
    }
    document.addEventListener('pointerdown', dismissProfile);
    return () => document.removeEventListener('pointerdown', dismissProfile);
  }, []);
  const { language, t } = useTranslation();
  const [currentUser, setCurrentUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedModule, setSelectedModule] = useState<string | null>(
    () => moduleFromHash(window.location.hash),
  );
  const shell = t.shell;

  async function loadProfile() {
    setLoading(true);
    setLoadError(null);
    try {
      setCurrentUser(await getCurrentUser(session.accessToken));
    } catch (error) {
      setLoadError(error instanceof Error ? error.message : shell.failed);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    const syncRoute = () => setSelectedModule(moduleFromHash(window.location.hash));
    window.addEventListener('hashchange', syncRoute);
    void loadProfile();
    return () => window.removeEventListener('hashchange', syncRoute);
  }, [session.accessToken]);

  const moduleLabel = (code: string) => t.nav.modules[code as ModuleCode];
  const accessibleModules = currentUser
    ? [
      ...(currentUser.enabledModules.includes('parishregistry') &&
        currentUser.permissions.includes('registry.dashboard:View')
        ? [{ code: 'dashboard', label: moduleLabel('dashboard') }]
        : []),
      ...currentUser.enabledModules.flatMap((code) => {
        if (code === 'dashboard') return [];
        const meta = moduleMeta[code as ModuleCode];
        const canView = meta && currentUser.permissions.some(
          (permission) => permission.startsWith(meta.permissionPrefix) && permission.endsWith(':View'),
        );
        return canView ? [{ code, label: moduleLabel(code) }] : [];
      }),
    ]
    : [];
  const groupedModules = sidebarGroups.map(group => ({
    ...group,
    modules: group.codes.flatMap(code => accessibleModules.filter(module => module.code === code)),
  })).filter(group => group.modules.length > 0);
  const groupedCodes = new Set<string>(sidebarGroups.flatMap(group => [...group.codes]));
  const otherModules = accessibleModules.filter(module => !groupedCodes.has(module.code));
  const selected = accessibleModules.find((module) => module.code === selectedModule);

  return (
    <main className={'workspace-layout' + (sidebarCollapsed ? ' is-sidebar-collapsed' : '')} lang={language}>
      <header className="workspace-header">
        <div className="header-leading">
          <span className="desktop-panel-toggle"><SidebarToggle expanded={!sidebarCollapsed} onClick={() => setSidebarCollapsed(value => !value)}
            label={sidebarCollapsed ? shell.expandSidebar : shell.collapseSidebar} /></span>
          <span className="mobile-panel-toggle"><SidebarToggle expanded={sidebarOpen} onClick={() => setSidebarOpen(value => !value)}
            label={sidebarOpen ? shell.closeSidebar : shell.openSidebar} /></span>
        <div className="workspace-header-context">
          <span className="header-context-label">{shell.church}</span>
          <span className="header-context-separator" aria-hidden="true">/</span>
          <strong>{selected?.label ?? 'EOTC ICAMIS'}</strong>
        </div>
        </div>
        <div className="workspace-header-actions">
          <LanguageSwitcher />
          <details ref={profileRef} className="workspace-profile" onBlur={event => {
            if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
          }} onKeyDown={event => {
            if (event.key === 'Escape') {
              event.currentTarget.open = false;
              event.currentTarget.querySelector('summary')?.focus();
            }
          }}>
            <summary aria-label={shell.profileMenu}>
              <span className="workspace-user-avatar" aria-hidden="true">{(currentUser?.userName ?? session.userName).slice(0, 1).toLocaleUpperCase()}</span>
            </summary>
            <div className="workspace-profile-menu">
              <div className="profile-menu-heading">
                <span className="workspace-user-avatar" aria-hidden="true">{(currentUser?.userName ?? session.userName).slice(0, 1).toLocaleUpperCase()}</span>
                <div><span>{shell.signedInAs}</span>
                  <div className="profile-menu-name">{currentUser?.userName ?? session.userName}</div></div>
              </div>
              <button className="workspace-signout" type="button" onClick={event => {
                const menu = event.currentTarget.closest('details');
                if (menu) menu.open = false;
                void onSignOut();
              }}>
                <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M10 4H5v16h5M14 8l4 4-4 4M9 12h9" /></svg>
                {shell.signOut}
              </button>
            </div>
          </details>
        </div>
      </header>

      <div className="workspace-content">
        <aside id="workspace-sidebar-panel" className={'workspace-sidebar' + (sidebarOpen ? ' is-open' : '')}>
          <div className="workspace-sidebar-heading">
            <div className="sidebar-brand-mark" aria-hidden="true"><img src="/church-emblem.png" alt="" /></div>
            <div><p className="sidebar-overline">EOTC · ICAMIS</p><h1>{shell.modules}</h1></div>
          </div>
          {loading && <p role="status">{shell.loading}</p>}
          {loadError && (
            <div className="workspace-error" role="alert">
              <p>{shell.failed}</p>
              <button type="button" onClick={() => void loadProfile()}>{shell.retry}</button>
            </div>
          )}
          {!loading && !loadError && accessibleModules.length === 0 && <p>{shell.noModules}</p>}
          <nav id="workspace-module-nav" aria-label={shell.modules}>
            {[...groupedModules.map(group => ({ label: t.nav.groups[group.key], modules: group.modules })),
              ...(otherModules.length ? [{ label: t.nav.other, modules: otherModules }] : [])
            ].map(group => <div className="sidebar-module-group" role="group" aria-label={group.label} key={group.label}>
              <div className="sidebar-module-group-label" aria-hidden="true">{group.label}</div>
              {group.modules.map(module => <ModuleNavItem key={module.code} code={module.code} label={module.label}
                selected={selectedModule === module.code} collapsed={rail}
                onSelect={() => { window.location.hash = moduleLink(module.code); setSidebarOpen(false); }} />)}
            </div>)}
          </nav>
          <div className="workspace-sidebar-footer"><span className="sidebar-footer-line" />{shell.church}</div>
        </aside>

        <section className="workspace-main" aria-live="polite">
          {selected ? (
            selected.code === 'dashboard' ? (
              <DashboardWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'audit' ? (
              <AuditWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'governance' ? (
              <GovernanceWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'organization' ? (
              <OrganizationWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'parishregistry' ? (
              <ParishRegistryWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'identity' ? (
              <>
                <UserManagementWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
                <RoleAccessWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
                <PeopleWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
              </>
            ) : selected.code === 'platform' ? (
              <PlatformWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'workflow' ? (
              <WorkflowWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'workforce' ? (
              <WorkforceWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : selected.code === 'finance' ? (
              <FinanceWorkspace accessToken={session.accessToken} permissions={currentUser?.permissions ?? []} />
            ) : (
              <>
              <p className="workspace-eyebrow">{shell.welcome}, {currentUser?.userName}</p>
              <h2>{selected.label}</h2>
              <p>{shell.underConstruction}</p>
              </>
            )
          ) : (
            <>
              <p className="workspace-eyebrow">{shell.welcome}, {currentUser?.userName ?? session.userName}</p>
              <h2>{shell.church}</h2>
              <p>{accessibleModules.length > 0 ? shell.choose : shell.noModules}</p>
            </>
          )}
        </section>
      </div>
    </main>
  );
}
