import React, { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, CheckCircle2, KeyRound, PauseCircle, ShieldAlert, Smartphone, UserPlus } from 'lucide-react';
import { Area, AreaChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { PlatformCompanyDetailDto } from '../../types/api';
import { ErrorBanner, KpiCard, LoadingState, Modal, StatusBadge } from '../../components/UiComponents';

export const PlatformCompanyDetailPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const { t } = usePreferences();
  const [data, setData] = useState<PlatformCompanyDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const [editOpen, setEditOpen] = useState(false);
  const [cName, setCName] = useState('');
  const [cLegal, setCLegal] = useState('');
  const [cEmail, setCEmail] = useState('');
  const [cPhone, setCPhone] = useState('');
  const [cAddress, setCAddress] = useState('');
  const [cIndustry, setCIndustry] = useState('');

  const [statusModal, setStatusModal] = useState<'suspend' | 'deactivate' | null>(null);
  const [statusReason, setStatusReason] = useState('');

  const [secOpen, setSecOpen] = useState(false);
  const [secName, setSecName] = useState('');
  const [secEmail, setSecEmail] = useState('');
  const [secPhone, setSecPhone] = useState('');
  const [secPwd, setSecPwd] = useState('');
  const [tempPwdDialog, setTempPwdDialog] = useState<{ email: string; pwd: string } | null>(null);

  const load = useCallback(async () => {
    if (!id) return;
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<PlatformCompanyDetailDto>(`/api/v1/platform/companies/${id}`);
      setData(res);
      setCName(res.name);
      setCLegal(res.legalName || '');
      setCEmail(res.email);
      setCPhone(res.phone || '');
      setCAddress(res.address || '');
      setCIndustry(res.industry || '');
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load company details.');
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    load();
  }, [load]);

  const handleSaveProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/companies/${id}`, {
        method: 'PUT',
        body: {
          name: cName,
          legalName: cLegal || null,
          email: cEmail,
          phone: cPhone || null,
          address: cAddress || null,
          industry: cIndustry || null,
        },
      });
      setEditOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Update failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleActivate = async () => {
    if (!id || !data) return;
    setBusy(true);
    setError(null);
    try {
      const legacy = data.administrators.length < 2;
      await apiRequest(`/api/v1/platform/companies/${id}/activate`, {
        method: 'POST',
        body: { confirmLegacyRecovery: legacy },
      });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Activation failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleStatusChange = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id || !statusModal) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/companies/${id}/${statusModal}`, {
        method: 'POST',
        body: { reason: statusReason },
      });
      setStatusModal(null);
      setStatusReason('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Status update failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleProvisionSecondary = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/companies/${id}/secondary-admin`, {
        method: 'POST',
        body: {
          fullName: secName,
          email: secEmail,
          phone: secPhone || null,
          temporaryPassword: secPwd || null,
        },
      });
      setSecOpen(false);
      setSecName(''); setSecEmail(''); setSecPhone(''); setSecPwd('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Provision failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleResetAdminPassword = async (adminId: string) => {
    setBusy(true);
    setError(null);
    try {
      const res = await apiRequest<{ email: string; temporaryPassword: string }>(
        `/api/v1/platform/administrators/${adminId}/reset-password`,
        { method: 'POST', body: {} }
      );
      setTempPwdDialog({ email: res.email, pwd: res.temporaryPassword });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Reset failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleResetAdminDevice = async (adminId: string) => {
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/platform/administrators/${adminId}/reset-device`, { method: 'POST' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Device reset failed.');
    } finally {
      setBusy(false);
    }
  };

  if (loading && !data) return <LoadingState />;

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <div className="toolbar">
          <Link to="/platform/companies" className="btn btn-outline btn-sm">
            <ArrowLeft size={15} />
          </Link>
          <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800 }}>{data?.name}</h2>
          {data && <StatusBadge status={data.status} />}
        </div>

        {data && (
          <div className="toolbar">
            <button type="button" className="btn btn-outline btn-sm" onClick={() => setEditOpen(true)}>
              {t.edit}
            </button>
            {data.status !== 'Active' && (
              <button type="button" className="btn btn-primary btn-sm" disabled={busy} onClick={handleActivate}>
                <CheckCircle2 size={15} />
                {t.activate}
              </button>
            )}
            {data.status === 'Active' && (
              <button type="button" className="btn btn-outline btn-sm" disabled={busy} onClick={() => setStatusModal('suspend')}>
                <PauseCircle size={15} />
                {t.suspend}
              </button>
            )}
            {data.status !== 'Deactivated' && (
              <button type="button" className="btn btn-danger btn-sm" disabled={busy} onClick={() => setStatusModal('deactivate')}>
                <ShieldAlert size={15} />
                {t.deactivate}
              </button>
            )}
          </div>
        )}
      </div>

      <ErrorBanner message={error} />

      {data && (
        <>
          <div className="grid-kpis">
            <KpiCard label={t.activeEmployees} value={`${data.activeEmployees} / ${data.totalEmployees}`} icon={<CheckCircle2 size={18} />} />
            <KpiCard label={t.presentToday} value={data.presentToday} icon={<CheckCircle2 size={18} />} accent="success" />
            <KpiCard label={t.lateToday} value={data.lateToday} icon={<PauseCircle size={18} />} accent="warning" />
            <KpiCard label={t.absentToday} value={data.absentToday} icon={<ShieldAlert size={18} />} accent="danger" />
          </div>

          <div className="grid-2">
            <div className="card">
              <div className="card-header">
                <h3 className="card-title">{t.companyProfile}</h3>
                <span className="mono" style={{ color: 'var(--text-muted)' }}>{data.slug}</span>
              </div>
              <div style={{ display: 'grid', gap: 8, fontSize: '0.9rem' }}>
                <div><strong>{t.companyEmail}:</strong> {data.email}</div>
                <div><strong>{t.legalName}:</strong> {data.legalName || '—'}</div>
                <div><strong>{t.companyPhone}:</strong> {data.phone || '—'}</div>
                <div><strong>{t.industry}:</strong> {data.industry || '—'}</div>
                <div><strong>{t.address}:</strong> {data.address || '—'}</div>
                <div><strong>{t.createdAt}:</strong> {new Date(data.createdAtUtc).toLocaleString()}</div>
                {data.suspensionReason && (
                  <div className="alert alert-error">{data.suspensionReason}</div>
                )}
              </div>
            </div>

            <div className="card">
              <div className="card-header">
                <h3 className="card-title">{t.attendanceTrend7d}</h3>
              </div>
              <div style={{ width: '100%', height: 220 }}>
                <ResponsiveContainer width="100%" height="100%">
                  <AreaChart data={data.attendanceTrend}>
                    <XAxis dataKey="date" stroke="var(--text-secondary)" fontSize={11} />
                    <YAxis stroke="var(--text-secondary)" fontSize={11} />
                    <Tooltip
                      contentStyle={{
                        background: 'var(--bg-surface)',
                        border: '1px solid var(--border)',
                        borderRadius: 10,
                      }}
                    />
                    <Area type="monotone" dataKey="presentCount" name={t.presentToday} stroke="#14b8a6" fill="rgba(20,184,166,0.22)" />
                    <Area type="monotone" dataKey="lateCount" name={t.lateToday} stroke="#f59e0b" fill="rgba(245,158,11,0.16)" />
                  </AreaChart>
                </ResponsiveContainer>
              </div>
            </div>
          </div>

          <div className="card">
            <div className="card-header">
              <h3 className="card-title">{t.navPlatformAdmins} ({data.administrators.length} / 2)</h3>
              {data.administrators.length < 2 && (
                <button type="button" className="btn btn-primary btn-sm" onClick={() => setSecOpen(true)}>
                  <UserPlus size={15} />
                  {t.provisionSecondaryAdmin}
                </button>
              )}
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t.fullName}</th>
                    <th>{t.email}</th>
                    <th>Tier</th>
                    <th>{t.status}</th>
                    <th>Device</th>
                    <th>{t.actions}</th>
                  </tr>
                </thead>
                <tbody>
                  {data.administrators.map((a) => (
                    <tr key={a.id}>
                      <td><strong>{a.fullName}</strong></td>
                      <td className="mono">{a.email}</td>
                      <td><span className="badge badge-accent">{a.adminTier || 'Primary'}</span></td>
                      <td><StatusBadge status={a.isActive ? 'Active' : 'Deactivated'} /></td>
                      <td>{a.hasActiveDevice ? t.deviceBound : t.deviceUnbound}</td>
                      <td>
                        <div className="toolbar">
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => handleResetAdminPassword(a.id)}>
                            <KeyRound size={14} />
                            {t.resetPassword}
                          </button>
                          {a.hasActiveDevice && (
                            <button type="button" className="btn btn-outline btn-sm" onClick={() => handleResetAdminDevice(a.id)}>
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
          </div>
        </>
      )}

      <Modal open={editOpen} title={t.edit} onClose={() => setEditOpen(false)}>
        <form onSubmit={handleSaveProfile} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>{t.companyName}</label><input className="input" required value={cName} onChange={(e) => setCName(e.target.value)} /></div>
          <div className="field"><label>{t.legalName}</label><input className="input" value={cLegal} onChange={(e) => setCLegal(e.target.value)} /></div>
          <div className="field"><label>{t.companyEmail}</label><input className="input" type="email" required value={cEmail} onChange={(e) => setCEmail(e.target.value)} /></div>
          <div className="field"><label>{t.companyPhone}</label><input className="input" value={cPhone} onChange={(e) => setCPhone(e.target.value)} /></div>
          <div className="field"><label>{t.industry}</label><input className="input" value={cIndustry} onChange={(e) => setCIndustry(e.target.value)} /></div>
          <div className="field"><label>{t.address}</label><input className="input" value={cAddress} onChange={(e) => setCAddress(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setEditOpen(false)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(statusModal)} title={statusModal === 'suspend' ? t.suspend : t.deactivate} onClose={() => setStatusModal(null)}>
        <form onSubmit={handleStatusChange} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field">
            <label>{t.reason} *</label>
            <textarea className="textarea" required minLength={3} rows={3} value={statusReason} onChange={(e) => setStatusReason(e.target.value)} />
          </div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setStatusModal(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-danger" disabled={busy}>{statusModal === 'suspend' ? t.suspend : t.deactivate}</button>
          </div>
        </form>
      </Modal>

      <Modal open={secOpen} title={t.provisionSecondaryAdmin} onClose={() => setSecOpen(false)}>
        <form onSubmit={handleProvisionSecondary} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>{t.adminName} *</label><input className="input" required value={secName} onChange={(e) => setSecName(e.target.value)} /></div>
          <div className="field"><label>{t.adminEmail} *</label><input className="input" type="email" required value={secEmail} onChange={(e) => setSecEmail(e.target.value)} /></div>
          <div className="field"><label>{t.adminPhone}</label><input className="input" value={secPhone} onChange={(e) => setSecPhone(e.target.value)} /></div>
          <div className="field"><label>{t.tempPasswordOptional}</label><input className="input" type="password" value={secPwd} onChange={(e) => setSecPwd(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setSecOpen(false)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.create}</button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(tempPwdDialog)} title={t.resetPassword} onClose={() => setTempPwdDialog(null)}>
        {tempPwdDialog && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div><strong>{t.email}:</strong> <span className="mono">{tempPwdDialog.email}</span></div>
            <div className="card mono" style={{ color: 'var(--accent-mint)' }}>{tempPwdDialog.pwd}</div>
            <button type="button" className="btn btn-primary" onClick={() => setTempPwdDialog(null)}>{t.close}</button>
          </div>
        )}
      </Modal>
    </>
  );
};
