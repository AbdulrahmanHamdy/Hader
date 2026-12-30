import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  CalendarCheck,
  Clock,
  KeyRound,
  LayoutDashboard,
  RefreshCw,
  UserCheck,
  UserX,
  Users,
} from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { CompanyDashboardDto } from '../../types/api';
import { ErrorBanner, KpiCard, LoadingState, Modal } from '../../components/UiComponents';

export const CompanyDashboardPage: React.FC = () => {
  const { t } = usePreferences();
  const [data, setData] = useState<CompanyDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [codes, setCodes] = useState<string[] | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<CompanyDashboardDto>('/api/v1/admin/dashboard');
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load company dashboard.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const regenerateCodes = async () => {
    setError(null);
    try {
      const res = await apiRequest<{ codes: string[] }>('/api/v1/admin/recovery-codes/regenerate', { method: 'POST' });
      setCodes(res.codes);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to regenerate codes.');
    }
  };

  if (loading && !data) return <LoadingState />;

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <div>
          <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
            <LayoutDashboard size={20} color="var(--accent-mint)" />
            {t.navCompanyDashboard}
          </h2>
          {data && <div className="mono" style={{ color: 'var(--text-secondary)', marginTop: 4 }}>{data.workDate}</div>}
        </div>
        <div className="toolbar">
          <button type="button" className="btn btn-outline btn-sm" onClick={regenerateCodes}>
            <KeyRound size={15} />
            {t.recoveryCodesBtn}
          </button>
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
            <KpiCard label={t.activeEmployees} value={data.totalActiveEmployees} icon={<Users size={18} />} />
            <KpiCard label={t.presentToday} value={data.presentCount} icon={<UserCheck size={18} />} accent="success" />
            <KpiCard label={t.lateToday} value={data.lateCount} icon={<Clock size={18} />} accent="warning" />
            <KpiCard label={t.absentToday} value={data.absentCount} icon={<UserX size={18} />} accent="danger" />
            <KpiCard label={t.checkedOutToday} value={data.checkedOutCount} icon={<CalendarCheck size={18} />} />
            <KpiCard
              label={t.missingPrevCheckout}
              value={data.missingCheckOutPreviousDaysCount}
              icon={<AlertTriangle size={18} />}
              accent={data.missingCheckOutPreviousDaysCount > 0 ? 'warning' : 'default'}
            />
          </div>

          <div className="card">
            <div className="card-header">
              <h3 className="card-title">{t.actions}</h3>
            </div>
            <div className="toolbar">
              <Link to="/company/employees" className="btn btn-outline">{t.navCompanyEmployees}</Link>
              <Link to="/company/attendance" className="btn btn-outline">{t.navCompanyAttendance}</Link>
              <Link to="/company/requests" className="btn btn-outline">{t.navCompanyRequests}</Link>
              <Link to="/company/leaves" className="btn btn-outline">{t.navCompanyLeaves}</Link>
              <Link to="/company/reports" className="btn btn-outline">{t.navCompanyReports}</Link>
              <Link to="/company/payroll" className="btn btn-outline">{t.navCompanyPayroll}</Link>
              <Link to="/company/settings" className="btn btn-primary">{t.navCompanySettings}</Link>
            </div>
          </div>
        </>
      )}

      <Modal open={Boolean(codes)} title={t.recoveryCodesBtn} onClose={() => setCodes(null)}>
        {codes && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div className="form-grid">
              {codes.map((c) => (
                <div key={c} className="card mono" style={{ padding: 10, textAlign: 'center', color: 'var(--accent-mint)' }}>
                  {c}
                </div>
              ))}
            </div>
            <button type="button" className="btn btn-primary" onClick={() => setCodes(null)}>{t.close}</button>
          </div>
        )}
      </Modal>
    </>
  );
};
