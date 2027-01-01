import React, { useCallback, useEffect, useState } from 'react';
import { CalendarCheck, Edit3, Plus, RefreshCw } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import {
  companyInputToUtcIso,
  DEFAULT_COMPANY_TIMEZONE,
  formatCompanyTime,
  toCompanyDateTimeInput,
} from '../../lib/time';
import type { AttendanceAdminListDto, CompanySettingsDto, EmployeeListItem, PagedResult } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination } from '../../components/UiComponents';

export const CompanyAttendancePage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<AttendanceAdminListDto[]>([]);
  const [employees, setEmployees] = useState<EmployeeListItem[]>([]);
  const [timeZoneId, setTimeZoneId] = useState<string>(DEFAULT_COMPANY_TIMEZONE);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [empFilter, setEmpFilter] = useState('');
  const [fromDate, setFromDate] = useState('');
  const [toDate, setToDate] = useState('');
  const [missingOnly, setMissingOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [manualOpen, setManualOpen] = useState(false);
  const [editing, setEditing] = useState<AttendanceAdminListDto | null>(null);
  const [mUserId, setMUserId] = useState('');
  const [mDate, setMDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [mIn, setMIn] = useState('');
  const [mOut, setMOut] = useState('');
  const [mReason, setMReason] = useState('');
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '20' });
      if (empFilter) qs.set('employeeId', empFilter);
      if (fromDate) qs.set('from', fromDate);
      if (toDate) qs.set('to', toDate);
      if (missingOnly) qs.set('missingCheckOutOnly', 'true');

      const [attRes, empRes, settingsRes] = await Promise.all([
        apiRequest<PagedResult<AttendanceAdminListDto>>(`/api/v1/admin/attendance?${qs.toString()}`),
        apiRequest<PagedResult<EmployeeListItem>>('/api/v1/admin/employees?page=1&pageSize=100'),
        apiRequest<CompanySettingsDto>('/api/v1/admin/settings'),
      ]);
      setItems(attRes.items);
      setTotalPages(attRes.totalPages);
      setTotalCount(attRes.totalCount);
      setEmployees(empRes.items);
      if (settingsRes?.timeZoneId) setTimeZoneId(settingsRes.timeZoneId);
      if (!mUserId && empRes.items.length > 0) setMUserId(empRes.items[0].id);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load attendance.');
    } finally {
      setLoading(false);
    }
  }, [page, empFilter, fromDate, toDate, missingOnly, mUserId]);

  useEffect(() => {
    load();
  }, [load]);

  const openUpsert = (row?: AttendanceAdminListDto) => {
    setEditing(row ?? null);
    if (row) {
      setMUserId(row.userId);
      setMDate(row.workDate);
      setMIn(toCompanyDateTimeInput(row.checkInUtc, timeZoneId));
      setMOut(toCompanyDateTimeInput(row.checkOutUtc, timeZoneId));
    } else {
      setMDate(new Date().toISOString().slice(0, 10));
      setMIn('');
      setMOut('');
    }
    setMReason('');
    setManualOpen(true);
  };

  const submitManual = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const checkInUtc = mIn ? companyInputToUtcIso(mIn, timeZoneId) : null;
      const checkOutUtc = mOut ? companyInputToUtcIso(mOut, timeZoneId) : null;
      if (editing) {
        await apiRequest(`/api/v1/admin/attendance/${editing.id}`, {
          method: 'PUT',
          body: { checkInUtc, checkOutUtc, reason: mReason },
        });
      } else {
        await apiRequest('/api/v1/admin/attendance/manual', {
          method: 'POST',
          body: { userId: mUserId, workDate: mDate, checkInUtc, checkOutUtc, reason: mReason },
        });
      }
      setManualOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Manual update failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <CalendarCheck size={20} color="var(--accent-mint)" />
          {t.navCompanyAttendance}
        </h2>
        <div className="toolbar">
          <button type="button" className="btn btn-outline btn-sm" onClick={load}>
            <RefreshCw size={15} />
            {t.refresh}
          </button>
          <button type="button" className="btn btn-primary btn-sm" onClick={() => openUpsert()}>
            <Plus size={15} />
            {t.manualAttendanceBtn}
          </button>
        </div>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        <div className="toolbar" style={{ marginBottom: 14 }}>
          <select className="select" style={{ width: 200 }} value={empFilter} onChange={(e) => { setPage(1); setEmpFilter(e.target.value); }}>
            <option value="">{t.all}</option>
            {employees.map((emp) => (
              <option key={emp.id} value={emp.id}>{emp.fullName}</option>
            ))}
          </select>
          <input className="input" style={{ width: 160 }} type="date" value={fromDate} onChange={(e) => { setPage(1); setFromDate(e.target.value); }} />
          <input className="input" style={{ width: 160 }} type="date" value={toDate} onChange={(e) => { setPage(1); setToDate(e.target.value); }} />
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
            <input type="checkbox" checked={missingOnly} onChange={(e) => { setPage(1); setMissingOnly(e.target.checked); }} />
            {t.missingPrevCheckout}
          </label>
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
                  <th>{t.workDate}</th>
                  <th>{t.checkInTime}</th>
                  <th>{t.checkOutTime}</th>
                  <th>{t.lateMinutes}</th>
                  <th>{t.workedMinutes}</th>
                  <th>{t.actions}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((row) => (
                  <tr key={row.id}>
                    <td>
                      <strong>{row.employeeName}</strong>
                      {row.isManuallyEdited && <span className="badge badge-accent" style={{ marginInlineStart: 6 }}>{t.manualEdited}</span>}
                    </td>
                    <td className="mono">{row.workDate}</td>
                    <td className="mono">{formatCompanyTime(row.checkInUtc, timeZoneId)}</td>
                    <td className="mono">
                      {row.checkOutUtc ? formatCompanyTime(row.checkOutUtc, timeZoneId) : row.isMissingCheckOut ? <span className="badge badge-danger">Missing</span> : '—'}
                    </td>
                    <td>{row.lateMinutes}</td>
                    <td>{row.workedMinutes ?? '—'}</td>
                    <td>
                      <button type="button" className="btn btn-outline btn-sm" onClick={() => openUpsert(row)}>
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

      <Modal open={manualOpen} title={t.manualAttendanceBtn} onClose={() => setManualOpen(false)}>
        <form onSubmit={submitManual} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          {!editing && (
            <>
              <div className="field">
                <label>{t.navCompanyEmployees}</label>
                <select className="select" value={mUserId} onChange={(e) => setMUserId(e.target.value)}>
                  {employees.map((emp) => (
                    <option key={emp.id} value={emp.id}>{emp.fullName}</option>
                  ))}
                </select>
              </div>
              <div className="field">
                <label>{t.workDate}</label>
                <input className="input" type="date" required value={mDate} onChange={(e) => setMDate(e.target.value)} />
              </div>
            </>
          )}
          <div className="field"><label>{t.checkInTime}</label><input className="input" type="datetime-local" value={mIn} onChange={(e) => setMIn(e.target.value)} /></div>
          <div className="field"><label>{t.checkOutTime}</label><input className="input" type="datetime-local" value={mOut} onChange={(e) => setMOut(e.target.value)} /></div>
          <div className="field"><label>{t.reason} *</label><textarea className="textarea" required minLength={5} rows={2} value={mReason} onChange={(e) => setMReason(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setManualOpen(false)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
