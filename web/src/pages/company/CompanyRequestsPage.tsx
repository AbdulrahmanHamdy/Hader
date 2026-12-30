import React, { useCallback, useEffect, useState } from 'react';
import { Check, ClipboardCheck, RefreshCw, X } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { CorrectionRequestDto, PagedResult, RequestStatus } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination, StatusBadge } from '../../components/UiComponents';

function fmtTime(utc?: string | null): string {
  if (!utc) return '--:--';
  return new Date(utc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export const CompanyRequestsPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<CorrectionRequestDto[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [status, setStatus] = useState<RequestStatus | ''>('Pending');
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [rejectTarget, setRejectTarget] = useState<CorrectionRequestDto | null>(null);
  const [reason, setReason] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '20' });
      if (status) qs.set('status', status);
      const res = await apiRequest<PagedResult<CorrectionRequestDto>>(`/api/v1/admin/corrections?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load correction requests.');
    } finally {
      setLoading(false);
    }
  }, [page, status]);

  useEffect(() => {
    load();
  }, [load]);

  const approve = async (id: string) => {
    setBusyId(id);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/corrections/${id}/approve`, { method: 'POST' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Approve failed.');
    } finally {
      setBusyId(null);
    }
  };

  const submitReject = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!rejectTarget) return;
    setBusyId(rejectTarget.id);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/corrections/${rejectTarget.id}/reject`, {
        method: 'POST',
        body: { reason },
      });
      setRejectTarget(null);
      setReason('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Reject failed.');
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <ClipboardCheck size={20} color="var(--accent-mint)" />
          {t.navCompanyRequests}
        </h2>
        <div className="toolbar">
          <select className="select" style={{ width: 170 }} value={status} onChange={(e) => { setPage(1); setStatus(e.target.value as RequestStatus | ''); }}>
            <option value="">{t.all}</option>
            <option value="Pending">{t.statusPending}</option>
            <option value="Approved">{t.statusApproved}</option>
            <option value="Rejected">{t.statusRejected}</option>
            <option value="Cancelled">{t.statusCancelled}</option>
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
            {items.map((item) => (
              <div key={item.id} className="card" style={{ background: 'var(--bg-elevated)' }}>
                <div className="card-header" style={{ marginBottom: 8 }}>
                  <div>
                    <strong>{item.employeeName}</strong>
                    <span className="mono" style={{ color: 'var(--text-secondary)', marginInlineStart: 10 }}>{item.workDate}</span>
                  </div>
                  <StatusBadge status={item.status} />
                </div>
                <div className="grid-2" style={{ fontSize: '0.86rem', marginBottom: 8 }}>
                  <div>
                    <strong>{t.original}:</strong> {t.checkInTime} {fmtTime(item.originalCheckInUtc)} • {t.checkOutTime} {fmtTime(item.originalCheckOutUtc)}
                  </div>
                  <div style={{ color: 'var(--accent-mint)' }}>
                    <strong>{t.proposed}:</strong> {t.checkInTime} {fmtTime(item.proposedCheckInUtc)} • {t.checkOutTime} {fmtTime(item.proposedCheckOutUtc)}
                  </div>
                </div>
                <div style={{ fontSize: '0.88rem', marginBottom: 10 }}>{item.reason}</div>
                {item.rejectionReason && <div className="alert alert-error" style={{ marginBottom: 8 }}>{item.rejectionReason}</div>}

                {item.status === 'Pending' && (
                  <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
                    <button type="button" className="btn btn-danger btn-sm" disabled={busyId === item.id} onClick={() => setRejectTarget(item)}>
                      <X size={15} />
                      {t.reject}
                    </button>
                    <button type="button" className="btn btn-primary btn-sm" disabled={busyId === item.id} onClick={() => approve(item.id)}>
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
        <form onSubmit={submitReject} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field">
            <label>{t.rejectionReason}</label>
            <textarea className="textarea" required minLength={3} rows={3} value={reason} onChange={(e) => setReason(e.target.value)} />
          </div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setRejectTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-danger" disabled={Boolean(busyId)}>{t.reject}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
