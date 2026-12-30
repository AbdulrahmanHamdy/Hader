import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { KeyRound, RefreshCw, Search, ShieldCheck, Smartphone } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PagedResult, PlatformAdminSummary } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination, StatusBadge } from '../../components/UiComponents';

export const PlatformAdministratorsPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<PlatformAdminSummary[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [tempPwd, setTempPwd] = useState<{ email: string; pwd: string } | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '20' });
      if (search.trim()) qs.set('search', search.trim());
      const res = await apiRequest<PagedResult<PlatformAdminSummary>>(`/api/v1/platform/administrators?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load administrators.');
    } finally {
      setLoading(false);
    }
  }, [page, search]);

  useEffect(() => {
    load();
  }, [load]);

  const toggleStatus = async (admin: PlatformAdminSummary) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/administrators/${admin.id}/status`, {
        method: 'PATCH',
        body: { isActive: !admin.isActive },
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Action failed.');
    }
  };

  const resetPwd = async (id: string) => {
    setError(null);
    try {
      const res = await apiRequest<{ email: string; temporaryPassword: string }>(
        `/api/v1/platform/administrators/${id}/reset-password`,
        { method: 'POST', body: {} }
      );
      setTempPwd({ email: res.email, pwd: res.temporaryPassword });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Reset failed.');
    }
  };

  const resetDevice = async (id: string) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/administrators/${id}/reset-device`, { method: 'POST' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Device reset failed.');
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <ShieldCheck size={20} color="var(--accent-mint)" />
          {t.navPlatformAdmins}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}>
          <RefreshCw size={15} />
          {t.refresh}
        </button>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        <div className="toolbar" style={{ marginBottom: 14 }}>
          <div style={{ position: 'relative', flex: 1, minWidth: 220 }}>
            <Search size={15} style={{ position: 'absolute', top: 12, insetInlineStart: 12, color: 'var(--text-muted)' }} />
            <input
              className="input"
              style={{ paddingInlineStart: 36 }}
              placeholder={t.search}
              value={search}
              onChange={(e) => {
                setPage(1);
                setSearch(e.target.value);
              }}
            />
          </div>
        </div>

        {loading ? (
          <LoadingState />
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t.fullName}</th>
                  <th>{t.companyName}</th>
                  <th>Tier</th>
                  <th>{t.status}</th>
                  <th>Device</th>
                  <th>{t.actions}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((a) => (
                  <tr key={a.id}>
                    <td>
                      <strong>{a.fullName}</strong>
                      <div className="mono" style={{ color: 'var(--text-secondary)' }}>{a.email}</div>
                    </td>
                    <td>
                      <Link to={`/platform/companies/${a.companyId}`} style={{ color: 'var(--accent-mint)', fontWeight: 600 }}>
                        {a.companyName}
                      </Link>
                    </td>
                    <td><span className="badge badge-accent">{a.adminTier || 'Primary'}</span></td>
                    <td><StatusBadge status={a.isActive ? 'Active' : 'Deactivated'} /></td>
                    <td>{a.hasActiveDevice ? t.deviceBound : t.deviceUnbound}</td>
                    <td>
                      <div className="toolbar">
                        <button type="button" className="btn btn-outline btn-sm" onClick={() => toggleStatus(a)}>
                          {a.isActive ? t.deactivate : t.activate}
                        </button>
                        <button type="button" className="btn btn-outline btn-sm" onClick={() => resetPwd(a.id)}>
                          <KeyRound size={14} />
                          {t.resetPassword}
                        </button>
                        {a.hasActiveDevice && (
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => resetDevice(a.id)}>
                            <Smartphone size={14} />
                            {t.resetDevice}
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>

      <Modal open={Boolean(tempPwd)} title={t.resetPassword} onClose={() => setTempPwd(null)}>
        {tempPwd && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div><strong>{t.email}:</strong> <span className="mono">{tempPwd.email}</span></div>
            <div className="card mono" style={{ color: 'var(--accent-mint)' }}>{tempPwd.pwd}</div>
            <button type="button" className="btn btn-primary" onClick={() => setTempPwd(null)}>{t.close}</button>
          </div>
        )}
      </Modal>
    </>
  );
};
