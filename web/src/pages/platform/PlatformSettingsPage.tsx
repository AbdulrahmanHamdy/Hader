import React, { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, RefreshCw, Settings } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PlatformSettingsOverviewDto } from '../../types/api';
import { ErrorBanner, KpiCard, LoadingState, StatusBadge } from '../../components/UiComponents';

export const PlatformSettingsPage: React.FC = () => {
  const { t } = usePreferences();
  const [data, setData] = useState<PlatformSettingsOverviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<PlatformSettingsOverviewDto>('/api/v1/platform/settings');
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load settings.');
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
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Settings size={20} color="var(--accent-mint)" />
          {t.navPlatformSettings}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}>
          <RefreshCw size={15} />
          {t.refresh}
        </button>
      </div>

      <ErrorBanner message={error} />

      {data && (
        <>
          <div className="grid-kpis">
            <KpiCard label="Database" value={data.databaseHealthy ? 'Healthy' : 'Unhealthy'} icon={<CheckCircle2 size={18} />} accent="success" />
            <KpiCard label="Environment" value={data.environmentName} icon={<Settings size={18} />} />
            <KpiCard label={t.totalCompanies} value={data.totalCompanies} icon={<Settings size={18} />} />
            <KpiCard label="Platform Admins" value={data.totalPlatformAdmins} icon={<Settings size={18} />} />
          </div>

          <div className="card">
            <div style={{ display: 'grid', gap: 12, fontSize: '0.92rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>SMTP Email Delivery</span>
                <StatusBadge status={data.smtpConfigured ? 'Active' : 'Pending'} />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>Firebase Push (FCM)</span>
                <StatusBadge status={data.pushConfigured ? 'Active' : 'Pending'} />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>Configured Web Portal URL</span>
                <span className="mono">{data.webPortalUrl || window.location.origin}</span>
              </div>
            </div>
          </div>
        </>
      )}
    </>
  );
};
