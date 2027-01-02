import { useEffect, useState } from 'react';
import { getParishData } from '../api';

type Props = { accessToken: string; permissions: string[] };
type Row = { id: string; [key: string]: unknown };

const STATUS_LABELS = ['Active', 'Inactive', 'Transferred', 'Deceased'];

function enumLabel(value: unknown, labels: string[]): string {
  if (typeof value === 'string') return value;
  if (typeof value === 'number') return labels[value] ?? String(value);
  return '—';
}

function formatDualDate(gregorian: unknown, dual: unknown): string {
  const d = dual as { ethiopian?: { formattedAm?: string } } | null | undefined;
  const eth = d?.ethiopian?.formattedAm;
  if (gregorian) return String(gregorian);
  return eth || '—';
}

export function DashboardWorkspace({ accessToken, permissions }: Props) {
  const canViewDashboard = permissions.includes('registry.dashboard:View');
  const canViewMembers = permissions.includes('registry.memberships:View');
  const canViewHouseholds = permissions.includes('registry.households:View');
  const canViewSacraments = permissions.includes('registry.sacraments:View');

  const [stats, setStats] = useState<{
    totalMembers: number;
    activeMembers: number;
    inactiveMembers: number;
    totalHouseholds: number;
    totalSacraments: number;
    recentMemberships: Row[];
  } | null>(null);
  const [people, setPeople] = useState<Row[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    setError('');
    setLoading(true);

    const loadStats = async () => {
      try {
        const [members, households, sacraments, peopleData] = await Promise.all([
          canViewMembers ? getParishData<Row[]>('memberships', accessToken) : Promise.resolve([]),
          canViewHouseholds ? getParishData<Row[]>('households', accessToken) : Promise.resolve([]),
          canViewSacraments ? getParishData<Row[]>('sacraments', accessToken) : Promise.resolve([]),
          canViewMembers ? getParishData<Row[]>('people', accessToken) : Promise.resolve([]),
        ]);

        if (!active) return;

        setPeople(peopleData);

        const totalMembers = members.length;
        const activeMembers = members.filter((m) => m.status === 'Active').length;
        const inactiveMembers = members.filter((m) => m.status === 'Inactive').length;
        const totalHouseholds = households.length;
        const totalSacraments = sacraments.length;
        const recentMemberships = members
          .filter((m) => m.joinedDate)
          .sort((a, b) => String(b.joinedDate).localeCompare(String(a.joinedDate)))
          .slice(0, 5);

        setStats({
          totalMembers,
          activeMembers,
          inactiveMembers,
          totalHouseholds,
          totalSacraments,
          recentMemberships,
        });
      } catch (e) {
        if (active) setError(e instanceof Error ? e.message : 'Unable to load dashboard data.');
      } finally {
        if (active) setLoading(false);
      }
    };

    void loadStats();
    return () => { active = false; };
  }, [accessToken, permissions, canViewMembers, canViewHouseholds, canViewSacraments]);

  function personName(id: unknown): string {
    if (!id) return '—';
    return (people.find((p) => p.id === id)?.fullName as string) ?? String(id);
  }

  if (!canViewDashboard) {
    return (
      <div className="governance-workspace">
        <div className="governance-heading">
          <div><p className="workspace-eyebrow">Dashboard</p><h2>Parish Overview</h2></div>
        </div>
        <p className="governance-muted">You do not have permission to view the Parish Dashboard.</p>
      </div>
    );
  }

  return (
    <div className="governance-workspace">
      <div className="governance-heading">
        <div><p className="workspace-eyebrow">Dashboard</p><h2>Parish Overview</h2></div>
      </div>

      {error && <p className="governance-feedback is-error" role="alert">{error}</p>}

      {loading ? (
        <p className="governance-muted">Loading dashboard statistics...</p>
      ) : stats ? (
        <>
          <div className="registry-summary-grid">
            {canViewMembers && (
              <>
                <div>
                  <span className="registry-stat-label">Total Members</span>
                  <strong>{stats.totalMembers}</strong>
                </div>
                <div>
                  <span className="registry-stat-label">Active Members</span>
                  <strong>{stats.activeMembers}</strong>
                </div>
                <div>
                  <span className="registry-stat-label">Inactive Members</span>
                  <strong>{stats.inactiveMembers}</strong>
                </div>
              </>
            )}
            {canViewHouseholds && (
              <div>
                <span className="registry-stat-label">Households</span>
                <strong>{stats.totalHouseholds}</strong>
              </div>
            )}
            {canViewSacraments && (
              <div>
                <span className="registry-stat-label">Sacrament Records</span>
                <strong>{stats.totalSacraments}</strong>
              </div>
            )}
          </div>

          {canViewMembers && stats.recentMemberships.length > 0 && (
            <div className="registry-detail-block">
              <h3>Recent Memberships</h3>
              <div className="governance-table-wrap">
                <table className="governance-table">
                  <thead>
                    <tr>
                      <th>Member #</th>
                      <th>Person</th>
                      <th>Status</th>
                      <th>Joined</th>
                    </tr>
                  </thead>
                  <tbody>
                    {stats.recentMemberships.map((m) => (
                      <tr key={m.id}>
                        <td><code>{String(m.memberNumber)}</code></td>
                        <td>{personName(m.personId)}</td>
                        <td>
                          <span className={`role-status ${m.status === 'Active' ? 'is-active' : 'is-inactive'}`}>
                            {enumLabel(m.status, STATUS_LABELS)}
                          </span>
                        </td>
                        <td>{formatDualDate(m.joinedDate, m.joinedDateDual)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {canViewMembers && stats.recentMemberships.length === 0 && (
            <div className="registry-detail-block">
              <p className="governance-muted">No recent memberships found.</p>
            </div>
          )}
        </>
      ) : null}
    </div>
  );
}
