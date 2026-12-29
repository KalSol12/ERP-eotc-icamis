import { useEffect, useRef, useState } from 'react';
import { getCurrentUser, type AuthResult, type CurrentUser } from '../api';
import { LanguageSwitcher, type Language } from './ui/LanguageSwitcher';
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

const moduleLabels: Record<string, { label: string; permissionPrefix: string }> = {
  dashboard: { label: 'Dashboard', permissionPrefix: 'registry.' },
  platform: { label: 'Platform', permissionPrefix: 'platform.' },
  organization: { label: 'Organization', permissionPrefix: 'org.' },
  identity: { label: 'Identity & Access', permissionPrefix: 'identity.' },
  audit: { label: 'Audit', permissionPrefix: 'audit.' },
  governance: { label: 'Governance & Administration', permissionPrefix: 'governance.' },
  workforce: { label: 'Workforce / HR', permissionPrefix: 'workforce.' },
  workflow: { label: 'Workflow', permissionPrefix: 'workflow.' },
  finance: { label: 'Finance', permissionPrefix: 'finance.' },
  procurement: { label: 'Procurement', permissionPrefix: 'procurement.' },
  inventory: { label: 'Inventory', permissionPrefix: 'inventory.' },
  assets: { label: 'Assets', permissionPrefix: 'assets.' },
  parishregistry: { label: 'Parish Registry', permissionPrefix: 'registry.' },
  education: { label: 'Education / Sunday School', permissionPrefix: 'education.' },
  operations: { label: 'Operations', permissionPrefix: 'operations.' },
};

const sidebarGroups = [
  { en: 'Parish life', am: 'የአጥቢያ ሕይወት', codes: ['dashboard', 'parishregistry', 'education', 'operations'] },
  { en: 'People & organization', am: 'ሰዎች እና አደረጃጀት', codes: ['workforce', 'organization', 'governance'] },
  { en: 'Finance & resources', am: 'ፋይናንስ እና ሀብት', codes: ['finance', 'procurement', 'inventory', 'assets'] },
  { en: 'Administration', am: 'አስተዳደር', codes: ['workflow', 'identity', 'audit', 'platform'] },
] as const;

const shellCopy = {
  en: {
    loading: 'Loading your workspace…',
    failed: 'Unable to load your account access.',
    retry: 'Try again',
    signOut: 'Sign out',
    welcome: 'Welcome',
    church: 'Church workspace',
    modules: 'Your modules',
    choose: 'Choose a module to continue.',
    underConstruction: 'This module workspace is not available yet.',
    noModules: 'No enabled modules are available to your account.',
  },
  am: {
    loading: 'የሥራ ቦታዎ በመጫን ላይ…',
    failed: 'የመለያ ፈቃድዎን መጫን አልተቻለም።',
    retry: 'እንደገና ይሞክሩ',
    signOut: 'ውጣ',
    welcome: 'እንኳን ደህና መጡ',
    church: 'የቤተ ክርስቲያን የሥራ ቦታ',
    modules: 'ሞጁሎችዎ',
    choose: 'ለመቀጠል ሞጁል ይምረጡ።',
    underConstruction: 'ይህ ሞጁል ገና ዝግጁ አይደለም።',
    noModules: 'ለመለያዎ የተከፈተ ሞጁል የለም።',
  },
} as const;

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
  const [language, setLanguage] = useState<Language>('en');
  const [currentUser, setCurrentUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedModule, setSelectedModule] = useState<string | null>(
    () => moduleFromHash(window.location.hash),
  );
  const t = shellCopy[language];

  async function loadProfile() {
    setLoading(true);
    setLoadError(null);
    try {
      setCurrentUser(await getCurrentUser(session.accessToken));
    } catch (error) {
      setLoadError(error instanceof Error ? error.message : t.failed);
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

  const accessibleModules = currentUser
    ? [
      ...(currentUser.enabledModules.includes('parishregistry') &&
        currentUser.permissions.includes('registry.dashboard:View')
        ? [{ code: 'dashboard', ...moduleLabels.dashboard }]
        : []),
      ...currentUser.enabledModules.flatMap((code) => {
        if (code === 'dashboard') return [];
        const module = moduleLabels[code];
        const canView = module && currentUser.permissions.some(
          (permission) => permission.startsWith(module.permissionPrefix) && permission.endsWith(':View'),
        );
        return canView ? [{ code, ...module }] : [];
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
            label={sidebarCollapsed ? (language === 'am' ? 'ዝርዝሩን ዘርጋ' : 'Expand sidebar') : (language === 'am' ? 'ዝርዝሩን አጥብብ' : 'Collapse sidebar')} /></span>
          <span className="mobile-panel-toggle"><SidebarToggle expanded={sidebarOpen} onClick={() => setSidebarOpen(value => !value)}
            label={sidebarOpen ? (language === 'am' ? 'ዝርዝሩን ዝጋ' : 'Close sidebar') : (language === 'am' ? 'ዝርዝሩን ክፈት' : 'Open sidebar')} /></span>
        <div className="workspace-header-context">
          <span className="header-context-label">{t.church}</span>
          <span className="header-context-separator" aria-hidden="true">/</span>
          <strong>{selected?.label ?? 'EOTC ICAMIS'}</strong>
        </div>
        </div>
        <div className="workspace-header-actions">
          <LanguageSwitcher value={language} onChange={setLanguage} />
          <details ref={profileRef} className="workspace-profile" onBlur={event => {
            if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
          }} onKeyDown={event => {
            if (event.key === 'Escape') {
              event.currentTarget.open = false;
              event.currentTarget.querySelector('summary')?.focus();
            }
          }}>
            <summary aria-label={language === 'am' ? 'የመለያ ዝርዝር' : 'Profile menu'}>
              <span className="workspace-user-avatar" aria-hidden="true">{(currentUser?.userName ?? session.userName).slice(0, 1).toLocaleUpperCase()}</span>
            </summary>
            <div className="workspace-profile-menu">
              <div className="profile-menu-heading">
                <span className="workspace-user-avatar" aria-hidden="true">{(currentUser?.userName ?? session.userName).slice(0, 1).toLocaleUpperCase()}</span>
                <div><span>{language === 'am' ? 'የገቡበት መለያ' : 'Signed in as'}</span>
                  <div className="profile-menu-name">{currentUser?.userName ?? session.userName}</div></div>
              </div>
              <button className="workspace-signout" type="button" onClick={event => {
                const menu = event.currentTarget.closest('details');
                if (menu) menu.open = false;
                void onSignOut();
              }}>
                <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M10 4H5v16h5M14 8l4 4-4 4M9 12h9" /></svg>
                {t.signOut}
              </button>
            </div>
          </details>
        </div>
      </header>

      <div className="workspace-content">
        <aside id="workspace-sidebar-panel" className={'workspace-sidebar' + (sidebarOpen ? ' is-open' : '')}>
          <div className="workspace-sidebar-heading">
            <div className="sidebar-brand-mark" aria-hidden="true"><img src="/church-emblem.png" alt="" /></div>
            <div><p className="sidebar-overline">EOTC · ICAMIS</p><h1>{t.modules}</h1></div>
          </div>
          {loading && <p role="status">{t.loading}</p>}
          {loadError && (
            <div className="workspace-error" role="alert">
              <p>{t.failed}</p>
              <button type="button" onClick={() => void loadProfile()}>{t.retry}</button>
            </div>
          )}
          {!loading && !loadError && accessibleModules.length === 0 && <p>{t.noModules}</p>}
          <nav id="workspace-module-nav" aria-label={t.modules}>
            {[...groupedModules.map(group => ({ label: group[language], modules: group.modules })),
              ...(otherModules.length ? [{ label: language === 'am' ? 'ሌሎች' : 'Other', modules: otherModules }] : [])
            ].map(group => <div className="sidebar-module-group" role="group" aria-label={group.label} key={group.label}>
              <div className="sidebar-module-group-label" aria-hidden="true">{group.label}</div>
              {group.modules.map(module => <ModuleNavItem key={module.code} code={module.code} label={module.label}
                selected={selectedModule === module.code} collapsed={rail}
                onSelect={() => { window.location.hash = moduleLink(module.code); setSidebarOpen(false); }} />)}
            </div>)}
          </nav>
          <div className="workspace-sidebar-footer"><span className="sidebar-footer-line" />{t.church}</div>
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
              <p className="workspace-eyebrow">{t.welcome}, {currentUser?.userName}</p>
              <h2>{selected.label}</h2>
              <p>{t.underConstruction}</p>
              </>
            )
          ) : (
            <>
              <p className="workspace-eyebrow">{t.welcome}, {currentUser?.userName ?? session.userName}</p>
              <h2>{t.church}</h2>
              <p>{accessibleModules.length > 0 ? t.choose : t.noModules}</p>
            </>
          )}
        </section>
      </div>
    </main>
  );
}
