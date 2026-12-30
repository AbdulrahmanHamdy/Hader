import React, { useCallback, useEffect, useState } from 'react';
import { Check, Inbox, RefreshCw, X } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type {
  CompanyProvisionResult,
  CompanyRegistrationRequestDto,
  PagedResult,
  RegistrationRequestStatus,
} from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination, StatusBadge } from '../../components/UiComponents';
import { ProvisionResultModal } from '../../components/ProvisionResultModal';

export const PlatformRegistrationRequestsPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<CompanyRegistrationRequestDto[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [status, setStatus] = useState<RegistrationRequestStatus | ''>('Pending');
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [rejectTarget, setRejectTarget] = useState<CompanyRegistrationRequestDto | null>(null);
  const [rejectReason, setRejectReason] = useState('');
  const [provisionResult, setProvisionResult] = useState<CompanyProvisionResult | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '15' });
      if (status) qs.set('status', status);
      const res = await apiRequest<PagedResult<CompanyRegistrationRequestDto>>(`/api/v1/platform/registration-requests?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load requests.');
    } finally {
      setLoading(false);
    }
  }, [page, status]);

  useEffect(() => {
    load();
  }, [load]);

  const handleApprove = async (item: CompanyRegistrationRequestDto) => {
    setBusyId(item.id);
    setError(null);
    try {
      const res = await apiRequest<CompanyProvisionResult>(
        `/api/v1/platform/registration-requests/${item.id}/approve`,
        { method: 'POST', body: {} }
      );
      setProvisionResult(res);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Approval failed.');
    } finally {
      setBusyId(null);
    }
  };

  const handleReject = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!rejectTarget) return;
    setBusyId(rejectTarget.id);
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/registration-requests/${rejectTarget.id}/reject`, {
        method: 'POST',
        body: { reason: rejectReason },
      });
      setRejectTarget(null);
      setRejectReason('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Rejection failed.');
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Inbox size={20} color="var(--accent-mint)" />
          {t.navPlatformRegistrations}
        </h2>
        <div className="toolbar">
          <select
            className="select"
            style={{ width: 170 }}
            value={status}
            onChange={(e) => {
              setPage(1);
              setStatus(e.target.value as RegistrationRequestStatus | '');
            }}
          >
            <option value="">{t.all}</option>
            <option value="Pending">{t.statusPending}</option>
            <option value="Approved">{t.statusApproved}</option>
            <option value="Rejected">{t.statusRejected}</option>
          </select>
          <button type="button" className="btn btn-outline btn-sm" onClick={load}>
            <RefreshCw size={15} />
            {t.refresh}
          </button>
        </div>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        {loading ? (
          <LoadingState />
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            {items.map((r) => (
              <div key={r.id} className="card" style={{ background: 'var(--bg-elevated)' }}>
                <div className="card-header" style={{ marginBottom: 10 }}>
                  <div>
                    <strong style={{ fontSize: '1rem' }}>{r.companyName}</strong>
                    <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
                      {r.companyEmail} • {r.companyPhone || '—'} • {r.industry || '—'}
                    </div>
                  </div>
                  <StatusBadge status={r.status} />
                </div>

                <div className="grid-2" style={{ fontSize: '0.85rem', marginBottom: 10 }}>
                  <div>
                    <strong>{t.primaryAdminInfo}:</strong> {r.primaryAdminName} (<span className="mono">{r.primaryAdminEmail}</span>)
                  </div>
                  <div>
                    <strong>{t.secondaryAdminInfo}:</strong> {r.secondaryAdminName} (<span className="mono">{r.secondaryAdminEmail}</span>)
                  </div>
                </div>

                {r.notes && <div style={{ fontSize: '0.83rem', color: 'var(--text-secondary)', marginBottom: 8 }}>{r.notes}</div>}
                {r.rejectionReason && <div className="alert alert-error" style={{ marginBottom: 8 }}>{r.rejectionReason}</div>}

                {r.status === 'Pending' && (
                  <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
                    <button
                      type="button"
                      className="btn btn-danger btn-sm"
                      disabled={busyId === r.id}
                      onClick={() => setRejectTarget(r)}
                    >
                      <X size={15} />
                      {t.reject}
                    </button>
                    <button
                      type="button"
                      className="btn btn-primary btn-sm"
                      disabled={busyId === r.id}
                      onClick={() => handleApprove(r)}
                    >
                      <Check size={15} />
                      {t.approve}
                    </button>
                  </div>
                )}
              </div>
            ))}
          </div>
        )}
        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>

      <Modal open={Boolean(rejectTarget)} title={t.reject} onClose={() => setRejectTarget(null)}>
        <form onSubmit={handleReject} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field">
            <label>{t.rejectionReason}</label>
            <textarea className="textarea" required minLength={3} rows={3} value={rejectReason} onChange={(e) => setRejectReason(e.target.value)} />
          </div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setRejectTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-danger" disabled={Boolean(busyId)}>{t.reject}</button>
          </div>
        </form>
      </Modal>

      <ProvisionResultModal result={provisionResult} onClose={() => setProvisionResult(null)} />
    </>
  );
};
