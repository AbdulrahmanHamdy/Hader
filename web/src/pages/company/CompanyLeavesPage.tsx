import React, { useCallback, useEffect, useState } from 'react';
import { Check, Download, Edit3, Inbox, RefreshCw, X } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError, downloadAuthorizedFile } from '../../lib/apiClient';
import type { LeaveBalanceDto, LeaveRequestDto, PagedResult, RequestStatus } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination, StatusBadge } from '../../components/UiComponents';

export const CompanyLeavesPage: React.FC = () => {
  const { t } = usePreferences();
  const [tab, setTab] = useState<'requests' | 'balances'>('requests');
  const [requests, setRequests] = useState<LeaveRequestDto[]>([]);
  const [balances, setBalances] = useState<LeaveBalanceDto[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [status, setStatus] = useState<RequestStatus | ''>('Pending');
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [rejectTarget, setRejectTarget] = useState<LeaveRequestDto | null>(null);
  const [rejectReason, setRejectReason] = useState('');

  const [balTarget, setBalTarget] = useState<LeaveBalanceDto | null>(null);
  const [annualDays, setAnnualDays] = useState('21');
  const [sickDays, setSickDays] = useState('10');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      if (tab === 'requests') {
        const qs = new URLSearchParams({ page: String(page), pageSize: '20' });
        if (status) qs.set('status', status);
        const res = await apiRequest<PagedResult<LeaveRequestDto>>(`/api/v1/admin/leave/requests?${qs.toString()}`);
        setRequests(res.items);
        setTotalPages(res.totalPages);
        setTotalCount(res.totalCount);
      } else {
        const res = await apiRequest<PagedResult<LeaveBalanceDto>>(`/api/v1/admin/leave/balances?page=${page}&pageSize=30`);
        setBalances(res.items);
        setTotalPages(res.totalPages);
        setTotalCount(res.totalCount);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load leaves.');
    } finally {
      setLoading(false);
    }
  }, [tab, page, status]);

  useEffect(() => {
    load();
  }, [load]);

  const approve = async (id: string) => {
    setBusyId(id);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/leave/requests/${id}/approve`, { method: 'POST' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Approval failed.');
    } finally {
      setBusyId(null);
    }
  };

  const cancelApproved = async (id: string) => {
    setBusyId(id);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/leave/requests/${id}/cancel`, { method: 'POST', body: {} });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Cancel failed.');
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
      await apiRequest(`/api/v1/admin/leave/requests/${rejectTarget.id}/reject`, {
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

  const submitBalance = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!balTarget) return;
    setBusyId(balTarget.userId);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/leave/balances/${balTarget.userId}?year=${balTarget.year}`, {
        method: 'PUT',
        body: { annualTotalDays: Number(annualDays), sickTotalDays: Number(sickDays) },
      });
      setBalTarget(null);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Balance update failed.');
    } finally {
      setBusyId(null);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Inbox size={20} color="var(--accent-mint)" />
          {t.navCompanyLeaves}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}>
          <RefreshCw size={15} />
          {t.refresh}
        </button>
      </div>

      <div className="tabs">
        <button
          type="button"
          className={`btn btn-sm ${tab === 'requests' ? 'btn-primary' : 'btn-outline'}`}
          onClick={() => { setPage(1); setTab('requests'); }}
        >
          {t.leaveTabRequests}
        </button>
        <button
          type="button"
          className={`btn btn-sm ${tab === 'balances' ? 'btn-primary' : 'btn-outline'}`}
          onClick={() => { setPage(1); setTab('balances'); }}
        >
          {t.leaveTabBalances}
        </button>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        {tab === 'requests' && (
          <div className="toolbar" style={{ marginBottom: 14 }}>
            <select className="select" style={{ width: 170 }} value={status} onChange={(e) => { setPage(1); setStatus(e.target.value as RequestStatus | ''); }}>
              <option value="">{t.all}</option>
              <option value="Pending">{t.statusPending}</option>
              <option value="Approved">{t.statusApproved}</option>
              <option value="Rejected">{t.statusRejected}</option>
              <option value="Cancelled">{t.statusCancelled}</option>
            </select>
          </div>
        )}

        {loading ? (
          <LoadingState />
        ) : tab === 'requests' ? (
          requests.length === 0 ? (
            <EmptyState />
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              {requests.map((r) => (
                <div key={r.id} className="card" style={{ background: 'var(--bg-elevated)' }}>
                  <div className="card-header" style={{ marginBottom: 6 }}>
                    <div>
                      <strong>{r.employeeName}</strong> • <span className="badge badge-accent">{r.type}</span>
                    </div>
                    <StatusBadge status={r.status} />
                  </div>
                  <div className="mono" style={{ fontSize: '0.82rem', color: 'var(--text-secondary)', marginBottom: 6 }}>
                    {r.startDate} → {r.endDate} {r.permissionMinutes ? `(${r.permissionMinutes} min)` : `(${r.deductedDays} d)`}
                  </div>
                  <div style={{ marginBottom: 8 }}>{r.reason}</div>
                  {r.rejectionReason && <div className="alert alert-error" style={{ marginBottom: 8 }}>{r.rejectionReason}</div>}

                  <div className="toolbar" style={{ justifyContent: 'space-between' }}>
                    <div>
                      {r.hasAttachment && (
                        <button
                          type="button"
                          className="btn btn-outline btn-sm"
                          onClick={() => downloadAuthorizedFile(`/api/v1/leave/requests/${r.id}/attachment`, r.attachmentFileName || 'attachment')}
                        >
                          <Download size={14} />
                          {t.viewAttachment}
                        </button>
                      )}
                    </div>
                    <div className="toolbar">
                      {r.status === 'Pending' && (
                        <>
                          <button type="button" className="btn btn-danger btn-sm" disabled={busyId === r.id} onClick={() => setRejectTarget(r)}>
                            <X size={14} />
                            {t.reject}
                          </button>
                          <button type="button" className="btn btn-primary btn-sm" disabled={busyId === r.id} onClick={() => approve(r.id)}>
                            <Check size={14} />
                            {t.approve}
                          </button>
                        </>
                      )}
                      {r.status === 'Approved' && (
                        <button type="button" className="btn btn-outline btn-sm" disabled={busyId === r.id} onClick={() => cancelApproved(r.id)}>
                          {t.cancelApprovedLeave}
                        </button>
                      )}
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )
        ) : balances.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t.fullName}</th>
                  <th>{t.annualBalance}</th>
                  <th>{t.sickBalance}</th>
                  <th>{t.actions}</th>
                </tr>
              </thead>
              <tbody>
                {balances.map((b) => (
                  <tr key={b.userId}>
                    <td>
                      <strong>{b.employeeName}</strong>
                      <div className="mono" style={{ color: 'var(--text-secondary)' }}>{b.employeeEmail}</div>
                    </td>
                    <td>{b.annualRemainingDays} / {b.annualTotalDays}</td>
                    <td>{b.sickRemainingDays} / {b.sickTotalDays}</td>
                    <td>
                      <button
                        type="button"
                        className="btn btn-outline btn-sm"
                        onClick={() => {
                          setBalTarget(b);
                          setAnnualDays(String(b.annualTotalDays));
                          setSickDays(String(b.sickTotalDays));
                        }}
                      >
                        <Edit3 size={14} />
                        {t.edit}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>

      <Modal open={Boolean(rejectTarget)} title={t.reject} onClose={() => setRejectTarget(null)}>
        <form onSubmit={submitReject} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>{t.rejectionReason}</label><textarea className="textarea" required minLength={3} rows={3} value={rejectReason} onChange={(e) => setRejectReason(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setRejectTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-danger">{t.reject}</button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(balTarget)} title={t.leaveTabBalances} onClose={() => setBalTarget(null)}>
        <form onSubmit={submitBalance} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div><strong>{balTarget?.employeeName}</strong> ({balTarget?.year})</div>
          <div className="field"><label>{t.annualBalance}</label><input className="input" type="number" step="0.5" min="0" required value={annualDays} onChange={(e) => setAnnualDays(e.target.value)} /></div>
          <div className="field"><label>{t.sickBalance}</label><input className="input" type="number" step="0.5" min="0" required value={sickDays} onChange={(e) => setSickDays(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setBalTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary">{t.save}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
