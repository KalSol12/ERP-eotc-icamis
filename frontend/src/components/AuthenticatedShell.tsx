import { useEffect, useState } from 'react';
import { getCurrentUser, type AuthResult, type CurrentUser } from '../api';
import { LanguageSwitcher, type Language } from './ui/LanguageSwitcher';
import { AuditWorkspace } from './AuditWorkspace';
import { FinanceWorkspace } from './FinanceWorkspace';
import { GovernanceWorkspace } from './GovernanceWorkspace';
import { OrganizationWorkspace } from './OrganizationWorkspace';
import { ParishRegistryWorkspace } from './ParishRegistryWorkspace';
import { PeopleWorkspace } from './PeopleWorkspace';
import { PlatformWorkspace } from './PlatformWorkspace';
import { WorkflowWorkspace } from './WorkflowWorkspace';
import { WorkforceWorkspace } from './WorkforceWorkspace';
import { UserManagementWorkspace } from './UserManagementWorkspace';

type Props = {
  session: AuthResult;
  onSignOut: () => Promise<void>;
};

const moduleLabels: Record<string, { label: string; permissionPrefix: string }> = {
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
  const [language, setLanguage] = useState<Language>('en');
  const [currentUser, setCurrentUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [selectedModule, setSelectedModule] = useState<string | null>(
    () => new URLSearchParams(window.location.hash.slice(1)).get('module'),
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
    const syncRoute = () => setSelectedModule(new URLSearchParams(window.location.hash.slice(1)).get('module'));
    window.addEventListener('hashchange', syncRoute);
    void loadProfile();
    return () => window.removeEventListener('hashchange', syncRoute);
  }, [session.accessToken]);

  const accessibleModules = currentUser
    ? currentUser.enabledModules.flatMap((code) => {
      const module = moduleLabels[code];
      const canView = module && currentUser.permissions.some(
        (permission) => permission.startsWith(module.permissionPrefix) && permission.endsWith(':View'),
      );
      return canView ? [{ code, ...module }] : [];
    })
    : [];
  const selected = accessibleModules.find((module) => module.code === selectedModule);

  return (
    <main className="workspace-layout" lang={language}>
      <header className="workspace-header">
        <div>
          <p className="workspace-eyebrow">{t.church}</p>
          <strong>EOTC ICAMIS</strong>
        </div>
        <div className="workspace-header-actions">
          <LanguageSwitcher value={language} onChange={setLanguage} />
          <span className="workspace-user">{currentUser?.userName ?? session.userName}</span>
          <button className="workspace-signout" type="button" onClick={() => void onSignOut()}>{t.signOut}</button>
        </div>
      </header>

      <div className="workspace-content">
        <aside className="workspace-sidebar">
          <h1>{t.modules}</h1>
          {loading && <p role="status">{t.loading}</p>}
          {loadError && (
            <div className="workspace-error" role="alert">
              <p>{t.failed}</p>
              <button type="button" onClick={() => void loadProfile()}>{t.retry}</button>
            </div>
          )}
          {!loading && !loadError && accessibleModules.length === 0 && <p>{t.noModules}</p>}
          <nav aria-label={t.modules}>
            {accessibleModules.map((module) => (
              <button
                key={module.code}
                type="button"
                className={selectedModule === module.code ? 'workspace-module is-selected' : 'workspace-module'}
                aria-current={selectedModule === module.code ? 'page' : undefined}
                onClick={() => { window.location.hash = `module=${encodeURIComponent(module.code)}`; }}
              >
                {module.label}
              </button>
            ))}
          </nav>
        </aside>

        <section className="workspace-main" aria-live="polite">
          {selected ? (
            selected.code === 'audit' ? (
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
