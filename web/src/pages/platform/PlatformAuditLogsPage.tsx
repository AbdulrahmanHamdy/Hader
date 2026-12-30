import React, { useCallback, useEffect, useState } from 'react';
import { Activity, FileText, RefreshCw } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PagedResult, PlatformActivityItem } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Pagination } from '../../components/UiComponents';

export const PlatformAuditLogsPage: React.FC<{ mode: 'activity' | 'audit' }> = ({ mode }) => {
  const { t } = usePreferences();
  const [items, setItems] = useState<PlatformActivityItem[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [actionFilter, setActionFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const endpoint = mode === 'activity' ? '/api/v1/platform/activity' : '/api/v1/platform/audit-logs';

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '25' });
      if (actionFilter.trim()) qs.set('action', actionFilter.trim());
      const res = await apiRequest<PagedResult<PlatformActivityItem>>(`${endpoint}?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load logs.');
    } finally {
      setLoading(false);
    }
  }, [endpoint, page, actionFilter]);

  useEffect(() => {
    load();
  }, [load]);

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          {mode === 'activity' ? <Activity size={20} color="var(--accent-mint)" /> : <FileText size={20} color="var(--accent-mint)" />}
          {mode === 'activity' ? t.navPlatformActivity : t.navPlatformAudit}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}>
          <RefreshCw size={15} />
          {t.refresh}
        </button>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        <div className="toolbar" style={{ marginBottom: 14 }}>
          <input
            className="input"
            style={{ maxWidth: 320 }}
            placeholder="Action filter (e.g. COMPANY_CREATED)"
            value={actionFilter}
            onChange={(e) => {
              setPage(1);
              setActionFilter(e.target.value);
            }}
          />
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
                  <th>{t.createdAt}</th>
                  <th>{t.actions}</th>
                  <th>{t.companyName}</th>
                  <th>Actor</th>
                  <th>Entity</th>
                  <th>IP</th>
                </tr>
              </thead>
              <tbody>
                {items.map((l) => (
                  <tr key={l.id}>
                    <td className="mono">{new Date(l.createdAtUtc).toLocaleString()}</td>
                    <td><span className="badge badge-accent">{l.action}</span></td>
                    <td>{l.companyName || 'Platform'}</td>
                    <td>{l.actorName || 'System'}</td>
                    <td className="mono">{l.entity} {l.entityId ? `(${l.entityId.slice(0, 8)}...)` : ''}</td>
                    <td className="mono">{l.ipAddress || '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>
    </>
  );
};
