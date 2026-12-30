import React, { useCallback, useEffect, useState } from 'react';
import { BarChart3, RefreshCw } from 'lucide-react';
import { Area, AreaChart, Bar, BarChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PlatformAnalyticsDto } from '../../types/api';
import { EmptyState, ErrorBanner, KpiCard, LoadingState } from '../../components/UiComponents';

export const PlatformAnalyticsPage: React.FC = () => {
  const { t } = usePreferences();
  const [days, setDays] = useState(14);
  const [data, setData] = useState<PlatformAnalyticsDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<PlatformAnalyticsDto>(`/api/v1/platform/analytics?days=${days}`);
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load analytics.');
    } finally {
      setLoading(false);
    }
  }, [days]);

  useEffect(() => {
    load();
  }, [load]);

  if (loading && !data) return <LoadingState />;

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <BarChart3 size={20} color="var(--accent-mint)" />
          {t.navPlatformAnalytics}
        </h2>
        <div className="toolbar">
          <select className="select" style={{ width: 130 }} value={days} onChange={(e) => setDays(Number(e.target.value))}>
            <option value={7}>7 Days</option>
            <option value={14}>14 Days</option>
            <option value={30}>30 Days</option>
            <option value={60}>60 Days</option>
          </select>
          <button type="button" className="btn btn-outline btn-sm" onClick={load}>
            <RefreshCw size={15} />
            {t.refresh}
          </button>
        </div>
      </div>

      <ErrorBanner message={error} />

      {data && (
        <>
          <div className="grid-kpis">
            <KpiCard label={t.totalCompanies} value={data.totalCompanies} icon={<BarChart3 size={18} />} />
            <KpiCard label={t.statusPending} value={data.registrationFunnel.pending} icon={<BarChart3 size={18} />} accent="warning" />
            <KpiCard label={t.statusApproved} value={data.registrationFunnel.approved} icon={<BarChart3 size={18} />} accent="success" />
            <KpiCard label={t.statusRejected} value={data.registrationFunnel.rejected} icon={<BarChart3 size={18} />} accent="danger" />
          </div>

          <div className="grid-2">
            <div className="card">
              <div className="card-header">
                <h3 className="card-title">{data.fromDate} → {data.toDate}</h3>
              </div>
              <div style={{ width: '100%', height: 280 }}>
                <ResponsiveContainer width="100%" height="100%">
                  <AreaChart data={data.dailyAttendanceTrend}>
                    <XAxis dataKey="date" stroke="var(--text-secondary)" fontSize={11} />
                    <YAxis stroke="var(--text-secondary)" fontSize={11} />
                    <Tooltip contentStyle={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 10 }} />
                    <Area type="monotone" dataKey="presentCount" name={t.presentToday} stroke="#14b8a6" fill="rgba(20,184,166,0.22)" />
                    <Area type="monotone" dataKey="lateCount" name={t.lateToday} stroke="#f59e0b" fill="rgba(245,158,11,0.16)" />
                    <Area type="monotone" dataKey="absentCount" name={t.absentToday} stroke="#ef4444" fill="rgba(239,68,68,0.14)" />
                  </AreaChart>
                </ResponsiveContainer>
              </div>
            </div>

            <div className="card">
              <div className="card-header">
                <h3 className="card-title">{t.companyOverview}</h3>
              </div>
              {data.topCompanies.length === 0 ? (
                <EmptyState />
              ) : (
                <div style={{ width: '100%', height: 280 }}>
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.topCompanies}>
                      <XAxis dataKey="companyName" stroke="var(--text-secondary)" fontSize={11} />
                      <YAxis stroke="var(--text-secondary)" fontSize={11} />
                      <Tooltip contentStyle={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 10 }} />
                      <Bar dataKey="presentDaysInRange" name={t.presentToday} fill="#14b8a6" radius={[6, 6, 0, 0]} />
                      <Bar dataKey="lateDaysInRange" name={t.lateToday} fill="#f59e0b" radius={[6, 6, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </div>
          </div>
        </>
      )}
    </>
  );
};
