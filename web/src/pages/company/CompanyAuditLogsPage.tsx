import React, { useCallback, useEffect, useState } from 'react';
import { FileText, RefreshCw } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import { formatCompanyDateTime } from '../../lib/time';
import type { AuditLogDto, PagedResult } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Pagination } from '../../components/UiComponents';

export const CompanyAuditLogsPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<AuditLogDto[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [action, setAction] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '25' });
      if (action.trim()) qs.set('action', action.trim());
      const res = await apiRequest<PagedResult<AuditLogDto>>(`/api/v1/admin/audit-logs?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load audit logs.');
    } finally {
      setLoading(false);
    }
  }, [page, action]);

  useEffect(() => {
    load();
  }, [load]);

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <FileText size={20} color="var(--accent-mint)" />
          {t.navCompanyAudit}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}><RefreshCw size={15} />{t.refresh}</button>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        <div className="toolbar" style={{ marginBottom: 14 }}>
          <input
            className="input"
            style={{ maxWidth: 300 }}
            placeholder="Filter by action..."
            value={action}
            onChange={(e) => { setPage(1); setAction(e.target.value); }}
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
                  <th>Actor</th>
                  <th>Entity</th>
                  <th>IP</th>
                </tr>
              </thead>
              <tbody>
                {items.map((l) => (
                  <tr key={l.id}>
                    <td className="mono">{formatCompanyDateTime(l.createdAtUtc)}</td>
                    <td><span className="badge badge-accent">{l.action}</span></td>
                    <td>{l.actorName || 'System'}</td>
                    <td className="mono">{l.entity}</td>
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
