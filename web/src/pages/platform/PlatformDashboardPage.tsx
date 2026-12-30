import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Activity,
  AlertTriangle,
  Building2,
  CheckCircle2,
  Clock,
  Inbox,
  RefreshCw,
  UserCheck,
  Users,
  UserX,
} from 'lucide-react';
import { Bar, BarChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PlatformDashboardDto } from '../../types/api';
import { EmptyState, ErrorBanner, KpiCard, LoadingState, StatusBadge } from '../../components/UiComponents';

export const PlatformDashboardPage: React.FC = () => {
  const { t } = usePreferences();
  const [data, setData] = useState<PlatformDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<PlatformDashboardDto>('/api/v1/platform/dashboard');
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load dashboard.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  if (loading && !data) return <LoadingState />;

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800 }}>{t.navPlatformDashboard}</h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load} disabled={loading}>
          <RefreshCw size={15} />
          {t.refresh}
        </button>
      </div>

      <ErrorBanner message={error} />

      {data && (
        <>
          <div className="grid-kpis">
            <KpiCard label={t.totalCompanies} value={data.totalCompanies} icon={<Building2 size={18} />} />
            <KpiCard label={t.activeCompanies} value={data.activeCompanies} icon={<CheckCircle2 size={18} />} accent="success" />
            <KpiCard label={t.suspendedCompanies} value={data.suspendedCompanies} icon={<AlertTriangle size={18} />} accent="warning" />
            <KpiCard label={t.pendingRegistrations} value={data.pendingRegistrationRequests} icon={<Inbox size={18} />} accent="warning" />
            <KpiCard label={t.totalEmployees} value={data.totalEmployees} icon={<Users size={18} />} />
            <KpiCard label={t.activeEmployees} value={data.activeEmployees} icon={<UserCheck size={18} />} accent="success" />
            <KpiCard label={t.presentToday} value={data.presentEmployeesToday} icon={<CheckCircle2 size={18} />} accent="success" />
            <KpiCard label={t.lateToday} value={data.lateEmployeesToday} icon={<Clock size={18} />} accent="warning" />
            <KpiCard label={t.absentToday} value={data.absentEmployeesToday} icon={<UserX size={18} />} accent="danger" />
          </div>

          <div className="grid-2">
            <div className="card">
              <div className="card-header">
                <h3 className="card-title">{t.companyOverview}</h3>
                <Link to="/platform/companies" className="btn btn-outline btn-sm">{t.viewDetails}</Link>
              </div>
              {data.companyOverview.length === 0 ? (
                <EmptyState />
              ) : (
                <div style={{ width: '100%', height: 260 }}>
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.companyOverview}>
                      <XAxis dataKey="name" stroke="var(--text-secondary)" fontSize={12} />
                      <YAxis stroke="var(--text-secondary)" fontSize={12} />
                      <Tooltip
                        contentStyle={{
                          background: 'var(--bg-surface)',
                          border: '1px solid var(--border)',
                          borderRadius: 10,
                          color: 'var(--text-primary)',
                        }}
                      />
                      <Bar dataKey="presentToday" name={t.presentToday} fill="#14b8a6" radius={[6, 6, 0, 0]} />
                      <Bar dataKey="lateToday" name={t.lateToday} fill="#f59e0b" radius={[6, 6, 0, 0]} />
                      <Bar dataKey="absentToday" name={t.absentToday} fill="#ef4444" radius={[6, 6, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </div>

            <div className="card">
              <div className="card-header">
                <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  <Activity size={17} color="var(--accent-mint)" />
                  {t.recentPlatformActivity}
                </h3>
                <Link to="/platform/activity" className="btn btn-outline btn-sm">{t.viewDetails}</Link>
              </div>
              {data.recentActivity.length === 0 ? (
                <EmptyState />
              ) : (
                <div className="table-wrap">
                  <table>
                    <thead>
                      <tr>
                        <th>{t.actions}</th>
                        <th>{t.companyName}</th>
                        <th>{t.createdAt}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {data.recentActivity.map((item) => (
                        <tr key={item.id}>
                          <td>
                            <div style={{ fontWeight: 700, fontSize: '0.84rem' }}>{item.action}</div>
                            <div style={{ fontSize: '0.76rem', color: 'var(--text-secondary)' }}>
                              {item.actorName || 'System'} • {item.entity}
                            </div>
                          </td>
                          <td>{item.companyName || 'Platform'}</td>
                          <td className="mono">{new Date(item.createdAtUtc).toLocaleString()}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>

          <div className="card">
            <div className="card-header">
              <h3 className="card-title">{t.companyOverview}</h3>
            </div>
            {data.companyOverview.length === 0 ? (
              <EmptyState />
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>{t.companyName}</th>
                      <th>{t.status}</th>
                      <th>{t.activeEmployees}</th>
                      <th>{t.presentToday}</th>
                      <th>{t.lateToday}</th>
                      <th>{t.absentToday}</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.companyOverview.map((c) => (
                      <tr key={c.companyId}>
                        <td>
                          <strong>{c.name}</strong>
                          <div className="mono" style={{ color: 'var(--text-muted)' }}>{c.slug}</div>
                        </td>
                        <td><StatusBadge status={c.status} /></td>
                        <td>{c.activeEmployees} / {c.totalEmployees}</td>
                        <td>{c.presentToday}</td>
                        <td>{c.lateToday}</td>
                        <td>{c.absentToday}</td>
                        <td>
                          <Link to={`/platform/companies/${c.companyId}`} className="btn btn-outline btn-sm">
                            {t.viewDetails}
                          </Link>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </>
  );
};
