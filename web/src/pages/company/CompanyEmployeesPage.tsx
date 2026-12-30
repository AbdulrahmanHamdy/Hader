import React, { useCallback, useEffect, useState } from 'react';
import { KeyRound, Plus, RefreshCw, Search, Smartphone, Users } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { EmployeeListItem, PagedResult } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination, StatusBadge } from '../../components/UiComponents';

export const CompanyEmployeesPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<EmployeeListItem[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [search, setSearch] = useState('');
  const [activeFilter, setActiveFilter] = useState<'' | 'true' | 'false'>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<EmployeeListItem | null>(null);
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [jobTitle, setJobTitle] = useState('');
  const [tempPassword, setTempPassword] = useState('');
  const [busy, setBusy] = useState(false);

  const [resetTarget, setResetTarget] = useState<EmployeeListItem | null>(null);
  const [resetPwdValue, setResetPwdValue] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '20' });
      if (search.trim()) qs.set('search', search.trim());
      if (activeFilter) qs.set('isActive', activeFilter);
      const res = await apiRequest<PagedResult<EmployeeListItem>>(`/api/v1/admin/employees?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load employees.');
    } finally {
      setLoading(false);
    }
  }, [page, search, activeFilter]);

  useEffect(() => {
    load();
  }, [load]);

  const openCreate = () => {
    setEditing(null);
    setFullName(''); setEmail(''); setPhone(''); setJobTitle(''); setTempPassword('');
    setFormOpen(true);
  };

  const openEdit = (emp: EmployeeListItem) => {
    setEditing(emp);
    setFullName(emp.fullName);
    setEmail(emp.email);
    setPhone(emp.phone || '');
    setJobTitle(emp.jobTitle || '');
    setFormOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      if (editing) {
        await apiRequest(`/api/v1/admin/employees/${editing.id}`, {
          method: 'PUT',
          body: { fullName, email, phone: phone || null, role: 'Employee', jobTitle: jobTitle || null },
        });
      } else {
        await apiRequest('/api/v1/admin/employees', {
          method: 'POST',
          body: {
            fullName,
            email,
            phone: phone || null,
            role: 'Employee',
            jobTitle: jobTitle || null,
            temporaryPassword: tempPassword,
          },
        });
      }
      setFormOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Save failed.');
    } finally {
      setBusy(false);
    }
  };

  const toggleStatus = async (emp: EmployeeListItem) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/employees/${emp.id}/status`, {
        method: 'PATCH',
        body: { isActive: !emp.isActive },
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Status update failed.');
    }
  };

  const resetDevice = async (id: string) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/employees/${id}/reset-device`, { method: 'POST' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Reset device failed.');
    }
  };

  const submitResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resetTarget) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/employees/${resetTarget.id}/reset-password`, {
        method: 'POST',
        body: { temporaryPassword: resetPwdValue },
      });
      setResetTarget(null);
      setResetPwdValue('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Reset password failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Users size={20} color="var(--accent-mint)" />
          {t.navCompanyEmployees}
        </h2>
        <div className="toolbar">
          <button type="button" className="btn btn-outline btn-sm" onClick={load}>
            <RefreshCw size={15} />
            {t.refresh}
          </button>
          <button type="button" className="btn btn-primary btn-sm" onClick={openCreate}>
            <Plus size={15} />
            {t.addEmployee}
          </button>
        </div>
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
          <select
            className="select"
            style={{ width: 150 }}
            value={activeFilter}
            onChange={(e) => {
              setPage(1);
              setActiveFilter(e.target.value as '' | 'true' | 'false');
            }}
          >
            <option value="">{t.all}</option>
            <option value="true">{t.statusActive}</option>
            <option value="false">{t.statusDeactivated}</option>
          </select>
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
                  <th>{t.jobTitle}</th>
                  <th>{t.status}</th>
                  <th>Device</th>
                  <th>{t.actions}</th>
                </tr>
              </thead>
              <tbody>
                {items.map((emp) => (
                  <tr key={emp.id}>
                    <td>
                      <strong>{emp.fullName}</strong>
                      <div className="mono" style={{ color: 'var(--text-secondary)' }}>{emp.email}</div>
                    </td>
                    <td>{emp.jobTitle || '—'}</td>
                    <td><StatusBadge status={emp.isActive ? 'Active' : 'Deactivated'} /></td>
                    <td>{emp.hasActiveDevice ? t.deviceBound : t.deviceUnbound}</td>
                    <td>
                      <div className="toolbar">
                        <button type="button" className="btn btn-outline btn-sm" onClick={() => openEdit(emp)}>{t.edit}</button>
                        <button type="button" className="btn btn-outline btn-sm" onClick={() => toggleStatus(emp)}>
                          {emp.isActive ? t.deactivate : t.activate}
                        </button>
                        <button type="button" className="btn btn-outline btn-sm" onClick={() => { setResetTarget(emp); setResetPwdValue(''); }}>
                          <KeyRound size={14} />
                          {t.resetPassword}
                        </button>
                        {emp.hasActiveDevice && (
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => resetDevice(emp.id)}>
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

      <Modal open={formOpen} title={editing ? t.edit : t.addEmployee} onClose={() => setFormOpen(false)}>
        <form onSubmit={handleSave} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>{t.fullName} *</label><input className="input" required value={fullName} onChange={(e) => setFullName(e.target.value)} /></div>
          <div className="field"><label>{t.email} *</label><input className="input" type="email" required value={email} onChange={(e) => setEmail(e.target.value)} /></div>
          <div className="field"><label>{t.phone}</label><input className="input" value={phone} onChange={(e) => setPhone(e.target.value)} /></div>
          <div className="field"><label>{t.jobTitle}</label><input className="input" value={jobTitle} onChange={(e) => setJobTitle(e.target.value)} /></div>
          {!editing && (
            <div className="field">
              <label>{t.password} * ({t.passwordRules})</label>
              <input className="input" type="password" required minLength={8} value={tempPassword} onChange={(e) => setTempPassword(e.target.value)} />
            </div>
          )}
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setFormOpen(false)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(resetTarget)} title={t.resetPassword} onClose={() => setResetTarget(null)}>
        <form onSubmit={submitResetPassword} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div><strong>{resetTarget?.fullName}</strong> ({resetTarget?.email})</div>
          <div className="field">
            <label>{t.newPassword} *</label>
            <input className="input" type="password" required minLength={8} value={resetPwdValue} onChange={(e) => setResetPwdValue(e.target.value)} />
          </div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setResetTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
