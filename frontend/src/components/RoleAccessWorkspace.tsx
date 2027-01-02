import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { getBusinessData, getOrganizationData, postBusinessResult, saveBusinessData } from '../api';

type Role = {
  id: string;
  code: string;
  name: string;
  description: string | null;
  isSystem: boolean;
  isActive: boolean;
  permissionCount: number;
};

type RoleDetail = Role & { permissions: string[] };

type Catalogue = {
  modules: { id: string; code: string; name: string; sortOrder: number }[];
  pages: { id: string; code: string; name: string; moduleCode: string; sortOrder: number }[];
  actions: { id: string; code: string; name: string; sortOrder: number }[];
  permissions: { id: string; pageId: string; actionId: string }[];
};

type User = { id: string; userName: string; displayName: string; isActive: boolean };

type Assignment = {
  id: string;
  roleId: string;
  role: { id: string; code: string; name: string } | null;
  assignedAtUtc: string;
  isActive: boolean;
  scopes: { organizationUnitId: string; includeDescendants: boolean }[];
};

type OrgUnit = { id: string; code: string; name: string; parentId: string | null };

type EffectiveAccess = {
  userId: string;
  isChurchWideReader: boolean;
  permissions: string[];
  grants: { roleCode: string; permissions: string[]; organizationUnitIds: string[] }[];
};

type PageRow = { code: string; name: string; keys: { key: string; action: string }[] };
type ModuleRow = { code: string; name: string; pages: PageRow[] };

function orderUnits(units: OrgUnit[]): { unit: OrgUnit; depth: number }[] {
  const byParent = new Map<string | null, OrgUnit[]>();
  for (const unit of units) {
    const list = byParent.get(unit.parentId) ?? [];
    list.push(unit);
    byParent.set(unit.parentId, list);
  }
  for (const list of byParent.values()) list.sort((a, b) => a.name.localeCompare(b.name));
  const ordered: { unit: OrgUnit; depth: number }[] = [];
  const walk = (parentId: string | null, depth: number) => {
    for (const unit of byParent.get(parentId) ?? []) {
      ordered.push({ unit, depth });
      walk(unit.id, depth + 1);
    }
  };
  walk(null, 0);
  return ordered;
}

export function RoleAccessWorkspace({ accessToken, permissions }: { accessToken: string; permissions: string[] }) {
  const canViewRoles = permissions.includes('identity.roles:View');
  const canCreateRoles = permissions.includes('identity.roles:Create');
  const canEditRoles = permissions.includes('identity.roles:Edit');
  const canViewPermissions = permissions.includes('identity.permissions:View');
  const canViewAssignments = permissions.includes('identity.roleassignments:View');
  const canEditAssignments = permissions.includes('identity.roleassignments:Edit');
  const canDeleteAssignments = permissions.includes('identity.roleassignments:Delete');
  const canViewUsers = permissions.includes('identity.users:View');
  const canViewUnits = permissions.includes('org.units:View');

  const [tab, setTab] = useState<'roles' | 'assignments'>(canViewRoles ? 'roles' : 'assignments');
  const [roles, setRoles] = useState<Role[]>([]);
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);
  const [users, setUsers] = useState<User[]>([]);
  const [units, setUnits] = useState<OrgUnit[]>([]);
  const [selectedRoleId, setSelectedRoleId] = useState<string | null>(null);
  const [roleDetail, setRoleDetail] = useState<RoleDetail | null>(null);
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(new Set());
  const [selectedUserId, setSelectedUserId] = useState('');
  const [assignments, setAssignments] = useState<Assignment[]>([]);
  const [access, setAccess] = useState<EffectiveAccess | null>(null);
  const [assignRoleId, setAssignRoleId] = useState('');
  const [scopes, setScopes] = useState<Record<string, boolean>>({});
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [revision, setRevision] = useState(0);
  const [showScopeHelp, setShowScopeHelp] = useState(false);

  useEffect(() => {
    let active = true;
    if (canViewRoles) void getBusinessData<Role[]>('identity/roles', accessToken)
      .then((rows) => { if (active) setRoles(rows); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (canViewPermissions) void getBusinessData<Catalogue>('identity/permissions', accessToken)
      .then((data) => { if (active) setCatalogue(data); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (canViewUsers) void getBusinessData<User[]>('identity/users', accessToken)
      .then((rows) => { if (active) setUsers(rows); })
      .catch((e: Error) => { if (active) setError(e.message); });
    if (canViewUnits) void getOrganizationData<OrgUnit[]>('units', accessToken)
      .then((rows) => { if (active) setUnits(rows); })
      .catch(() => {});
    return () => { active = false; };
  }, [accessToken, canViewRoles, canViewPermissions, canViewUsers, canViewUnits, revision]);

  useEffect(() => {
    let active = true;
    if (!selectedRoleId) { setRoleDetail(null); setSelectedKeys(new Set()); return; }
    void getBusinessData<RoleDetail>(`identity/roles/${selectedRoleId}`, accessToken)
      .then((detail) => {
        if (!active) return;
        setRoleDetail(detail);
        setSelectedKeys(new Set(detail.permissions));
      })
      .catch((e: Error) => { if (active) setError(e.message); });
    return () => { active = false; };
  }, [selectedRoleId, accessToken, revision]);

  useEffect(() => {
    let active = true;
    if (!selectedUserId) { setAssignments([]); setAccess(null); return; }
    void getBusinessData<Assignment[]>(`identity/users/${selectedUserId}/roles`, accessToken)
      .then((rows) => { if (active) setAssignments(rows.filter((row) => row.isActive)); })
      .catch((e: Error) => { if (active) setError(e.message); });
    void getBusinessData<EffectiveAccess>(`identity/users/${selectedUserId}/access`, accessToken)
      .then((data) => { if (active) setAccess(data); })
      .catch(() => {});
    return () => { active = false; };
  }, [selectedUserId, accessToken, revision]);

  const matrix = useMemo(() => {
    if (!catalogue) return [] as ModuleRow[];
    const actionById = new Map(catalogue.actions.map((action) => [action.id, action]));
    const result: ModuleRow[] = [];
    for (const module of catalogue.modules) {
      const pages: PageRow[] = [];
      for (const page of catalogue.pages.filter((item) => item.moduleCode === module.code)) {
        const keys = catalogue.permissions
          .filter((permission) => permission.pageId === page.id)
          .flatMap((permission) => {
            const action = actionById.get(permission.actionId);
            return action ? [{ key: `${page.code}:${action.code}`, action: action.name, sortOrder: action.sortOrder }] : [];
          })
          .sort((a, b) => a.sortOrder - b.sortOrder)
          .map(({ key, action }) => ({ key, action }));
        if (keys.length > 0) pages.push({ code: page.code, name: page.name, keys });
      }
      if (pages.length > 0) result.push({ code: module.code, name: module.name, pages });
    }
    return result;
  }, [catalogue]);

  const orderedUnits = useMemo(() => orderUnits(units), [units]);
  const unitNameById = useMemo(() => new Map(units.map((unit) => [unit.id, unit.name])), [units]);

  function toggleKey(key: string, checked: boolean) {
    setSelectedKeys((previous) => {
      const next = new Set(previous);
      if (checked) next.add(key); else next.delete(key);
      return next;
    });
  }

  function togglePage(keys: string[], checked: boolean) {
    setSelectedKeys((previous) => {
      const next = new Set(previous);
      for (const key of keys) { if (checked) next.add(key); else next.delete(key); }
      return next;
    });
  }

  async function createRole(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const value = (key: string) => String(data.get(key) ?? '').trim();
    setBusy(true); setError(''); setNotice('');
    try {
      const created = await postBusinessResult<{ id: string; code: string; name: string }>('identity/roles', {
        code: value('code'), name: value('name'), description: value('description') || null,
      }, accessToken);
      form.reset();
      setNotice(`Role '${created.name}' created. Bind permissions to it below.`);
      setRevision((n) => n + 1);
      setSelectedRoleId(created.id);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to create role.'); }
    finally { setBusy(false); }
  }

  async function savePermissions(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedRoleId) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`identity/roles/${selectedRoleId}/permissions`, 'PUT', {
        permissions: [...selectedKeys].sort(),
      }, accessToken);
      setNotice('Role permissions saved.');
      setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to save permissions.'); }
    finally { setBusy(false); }
  }

  async function assignRole(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedUserId || !assignRoleId) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await postBusinessResult(`identity/users/${selectedUserId}/roles`, {
        roleId: assignRoleId,
        scopes: Object.entries(scopes).map(([organizationUnitId, includeDescendants]) => ({ organizationUnitId, includeDescendants })),
      }, accessToken);
      setNotice('Role assigned. The user must sign in again to receive the new access.');
      setAssignRoleId('');
      setScopes({});
      setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to assign role.'); }
    finally { setBusy(false); }
  }

  async function removeAssignment(assignmentId: string) {
    if (!selectedUserId) return;
    setBusy(true); setError(''); setNotice('');
    try {
      await saveBusinessData(`identity/users/${selectedUserId}/roles/${assignmentId}`, 'DELETE', null, accessToken);
      setNotice('Role assignment removed.');
      setRevision((n) => n + 1);
    } catch (e) { setError(e instanceof Error ? e.message : 'Unable to remove role assignment.'); }
    finally { setBusy(false); }
  }

  const canUseRoles = canViewRoles || canViewAssignments;

  return <div className="governance-workspace">
    <div className="governance-heading">
      <div><p className="workspace-eyebrow">Identity &amp; access</p><h2>Roles &amp; permissions</h2></div>
      <p>Roles collect permissions; assigning a role to a user makes those permissions effective inside the chosen organization scope.</p>
    </div>
    {error && <p role="alert" className="governance-feedback is-error">{error}</p>}
    {notice && <p role="status" className="governance-feedback">{notice}</p>}
    {!canUseRoles && <p className="governance-muted">Your account does not have permission to view roles or role assignments.</p>}

    {canUseRoles && <nav className="governance-tabs" aria-label="Roles and assignments">
      {canViewRoles && <button type="button" className={'governance-tab' + (tab === 'roles' ? ' is-active' : '')} onClick={() => setTab('roles')}>Roles</button>}
      {canViewAssignments && <button type="button" className={'governance-tab' + (tab === 'assignments' ? ' is-active' : '')} onClick={() => setTab('assignments')}>User role assignments</button>}
    </nav>}

    {tab === 'roles' && canViewRoles && <>
      <div className="governance-table-wrap"><table className="governance-table">
        <thead><tr><th>Code</th><th>Name</th><th>Permissions</th><th>Status</th><th /></tr></thead>
        <tbody>
          {roles.map((role) => <tr key={role.id} className={role.id === selectedRoleId ? 'is-selected-row' : ''}>
            <td><code>{role.code}</code></td>
            <td>{role.name}</td>
            <td><span className="role-count-badge">{role.permissionCount}</span></td>
            <td>
              <span className={`role-status ${role.isActive ? 'is-active' : 'is-inactive'}`}>
                {role.isActive ? (role.isSystem ? 'Active · system' : 'Active') : 'Inactive'}
              </span>
            </td>
            <td><button type="button" className={'governance-action' + (role.id === selectedRoleId ? ' is-active' : '')} onClick={() => setSelectedRoleId(role.id)}>
              {role.id === selectedRoleId ? 'Close' : 'Edit permissions'}
            </button></td>
          </tr>)}
          {!roles.length && <tr><td className="governance-empty" colSpan={5}>No roles found.</td></tr>}
        </tbody>
      </table></div>

      {canCreateRoles && <form className="governance-form" onSubmit={(event) => void createRole(event)}>
        <h3>Create role</h3>
        <label className="governance-field"><span>Code</span><input name="code" required maxLength={100} placeholder="parish-registrar" /></label>
        <label className="governance-field"><span>Name</span><input name="name" required maxLength={200} /></label>
        <label className="governance-field"><span>Description</span><input name="description" maxLength={500} /></label>
        <button className="governance-primary" disabled={busy}>Create role</button>
      </form>}

      {selectedRoleId && roleDetail && <form className="governance-form" onSubmit={(event) => void savePermissions(event)}>
        <h3>Permissions for {roleDetail.name} <span className="role-badge">({selectedKeys.size} selected)</span></h3>
        {!canViewPermissions && <p className="governance-muted">The permission catalogue is not available to your account.</p>}
        {canViewPermissions && <div className="role-matrix">
          {matrix.map((module) => <section className="role-matrix-group" key={module.code}>
            <h4>{module.name}</h4>
            {module.pages.map((page) => {
              const allSelected = page.keys.every((entry) => selectedKeys.has(entry.key));
              const someSelected = page.keys.some((entry) => selectedKeys.has(entry.key));
              return <div className={`role-page ${allSelected ? 'is-all-selected' : ''} ${someSelected ? 'is-partial-selected' : ''}`} key={page.code}>
                <div className="role-page-title">
                  <label className="governance-checkbox">
                    <input type="checkbox" checked={allSelected} onChange={(event) => togglePage(page.keys.map((entry) => entry.key), event.target.checked)} />
                    <span>{page.name}</span>
                  </label>
                  <code>{page.code}</code>
                </div>
                <div className="role-actions">
                  {page.keys.map((entry) => <label className="governance-checkbox" key={entry.key}>
                    <input type="checkbox" checked={selectedKeys.has(entry.key)} onChange={(event) => toggleKey(entry.key, event.target.checked)} />
                    <span>{entry.action}</span>
                  </label>)}
                </div>
              </div>;
            })}
          </section>)}
        </div>}
        <button className="governance-primary" disabled={busy || !canEditRoles}>Save permissions</button>
      </form>}
    </>}

    {tab === 'assignments' && canViewAssignments && <>
      {!canViewUsers && <p className="governance-muted">The user list is not available to your account.</p>}
      {canViewUsers && <label className="governance-field governance-meeting-picker"><span>User</span>
        <select value={selectedUserId} onChange={(event) => setSelectedUserId(event.target.value)}>
          <option value="">Select a user…</option>
          {users.map((user) => <option key={user.id} value={user.id}>{user.displayName} ({user.userName})</option>)}
        </select>
      </label>}

      {selectedUserId && <>
        <div className="governance-table-wrap"><table className="governance-table">
          <thead><tr><th>Role</th><th>Organization scope</th><th>Assigned</th><th /></tr></thead>
          <tbody>
            {assignments.map((assignment) => <tr key={assignment.id}>
              <td>{assignment.role ? `${assignment.role.name} (${assignment.role.code})` : assignment.roleId}</td>
              <td>{assignment.scopes.length ? assignment.scopes.map((scope) => `${unitNameById.get(scope.organizationUnitId) ?? scope.organizationUnitId}${scope.includeDescendants ? ' + sub-units' : ''}`).join(', ') : '—'}</td>
              <td>{new Date(assignment.assignedAtUtc).toLocaleDateString()}</td>
              <td>{canDeleteAssignments && <button type="button" className="governance-action is-destructive" disabled={busy} onClick={() => void removeAssignment(assignment.id)}>Remove</button>}</td>
            </tr>)}
            {!assignments.length && <tr><td className="governance-empty" colSpan={4}>This user has no active role assignments.</td></tr>}
          </tbody>
        </table></div>

        {canEditAssignments && <form className="governance-form" onSubmit={(event) => void assignRole(event)}>
          <h3>Assign a role</h3>
          <div className="role-assignment-help">
            <p><strong>How it works:</strong> Assign a role to grant the user all permissions in that role. Choose one or more organization units to limit where the role applies. Leave "include sub-units" unchecked to apply the role only to the selected unit, or check it to extend access to all child units.</p>
          </div>
          <label className="governance-field"><span>Role</span>
            <select value={assignRoleId} onChange={(event) => setAssignRoleId(event.target.value)} required>
              <option value="">Select a role…</option>
              {roles.map((role) => <option key={role.id} value={role.id}>{role.name} <small>({role.code})</small></option>)}
            </select>
          </label>
          <div className="governance-field">
            <span>Organization scope <span className="field-required">required</span></span>
            <button type="button" className="governance-help-link" onClick={() => setShowScopeHelp(!showScopeHelp)}>{showScopeHelp ? 'Hide help' : 'What is scope?'}</button>
            {showScopeHelp && <div className="governance-help-box">
              <p><strong>Organization scope</strong> determines where in the organization hierarchy the user's role applies:</p>
              <ul>
                <li><strong>No scope selected:</strong> The role applies church-wide (all organization units)</li>
                <li><strong>Single unit:</strong> The role applies only to that specific organization unit</li>
                <li><strong>Include sub-units:</strong> The role applies to the selected unit AND all its child units in the hierarchy</li>
              </ul>
              <p><em>Example: Assigning "Parish Registrar" with "include sub-units" to the "Parish" unit gives that person access to manage parish records across all departments under the parish.</em></p>
            </div>}
            {!canViewUnits && <p className="governance-muted">The organization units are not available to your account.</p>}
            {canViewUnits && <div className="role-scope-list">
              {orderedUnits.map(({ unit, depth }) => {
                const selected = unit.id in scopes;
                return <div className={`role-scope-row ${selected ? 'is-selected' : ''}`} key={unit.id} style={{ paddingLeft: depth * 16 }}>
                  <label className="governance-checkbox">
                    <input type="checkbox" checked={selected} onChange={(event) => setScopes((previous) => {
                      const next = { ...previous };
                      if (event.target.checked) next[unit.id] = false; else delete next[unit.id];
                      return next;
                    })} />
                    <span>{unit.name} <small>({unit.code})</small></span>
                  </label>
                  {selected && <label className="governance-checkbox role-scope-sub">
                    <input type="checkbox" checked={scopes[unit.id]} onChange={(event) => setScopes((previous) => ({ ...previous, [unit.id]: event.target.checked }))} />
                    <span>include sub-units</span>
                  </label>}
                </div>;
              })}
              {!orderedUnits.length && <p className="governance-muted">No organization units found.</p>}
            </div>}
          </div>
          <button className="governance-primary" disabled={busy || !assignRoleId || Object.keys(scopes).length === 0}>Assign role</button>
        </form>}

        {access && <div className="role-matrix-group">
          <h4>Effective access{access.isChurchWideReader ? ' · church-wide reader' : ''}</h4>
          <div className="role-summary">
            {access.permissions.map((key) => <span className="role-chip" key={key}>{key}</span>)}
            {!access.permissions.length && <span className="governance-muted">No permissions resolved for this user.</span>}
          </div>
          {access.grants.map((grant) => <p className="governance-muted" key={grant.roleCode}>
            {grant.roleCode}: {grant.permissions.length} permission(s) in {grant.organizationUnitIds.length} scope(s)
          </p>)}
        </div>}
      </>}
    </>}
  </div>;
}
