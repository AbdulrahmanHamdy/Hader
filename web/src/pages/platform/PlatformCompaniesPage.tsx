import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Building2, Plus, RefreshCw, Search } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type {
  CompanyProvisionResult,
  CompanyStatus,
  PagedResult,
  PlatformCompanyListItem,
} from '../../types/api';
import {
  EmptyState,
  ErrorBanner,
  LoadingState,
  Modal,
  Pagination,
  StatusBadge,
} from '../../components/UiComponents';
import { ProvisionResultModal } from '../../components/ProvisionResultModal';

export const PlatformCompaniesPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<PlatformCompanyListItem[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [status, setStatus] = useState<CompanyStatus | ''>('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [createOpen, setCreateOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [provisionResult, setProvisionResult] = useState<CompanyProvisionResult | null>(null);

  const [name, setName] = useState('');
  const [legalName, setLegalName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [address, setAddress] = useState('');
  const [industry, setIndustry] = useState('');
  const [timeZoneId, setTimeZoneId] = useState('Africa/Cairo');
  const [pName, setPName] = useState('');
  const [pEmail, setPEmail] = useState('');
  const [pPhone, setPPhone] = useState('');
  const [pPass, setPPass] = useState('');
  const [sName, setSName] = useState('');
  const [sEmail, setSEmail] = useState('');
  const [sPhone, setSPhone] = useState('');
  const [sPass, setSPass] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const qs = new URLSearchParams({ page: String(page), pageSize: '15' });
      if (status) qs.set('status', status);
      if (search.trim()) qs.set('search', search.trim());
      const res = await apiRequest<PagedResult<PlatformCompanyListItem>>(`/api/v1/platform/companies?${qs.toString()}`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load companies.');
    } finally {
      setLoading(false);
    }
  }, [page, status, search]);

  useEffect(() => {
    load();
  }, [load]);

  const handleManualCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setFormError(null);
    setBusy(true);
    try {
      const res = await apiRequest<CompanyProvisionResult>('/api/v1/platform/companies', {
        method: 'POST',
        body: {
          companyName: name,
          legalName: legalName || null,
          companyEmail: email,
          companyPhone: phone || null,
          address: address || null,
          industry: industry || null,
          timeZoneId,
          primaryAdmin: {
            fullName: pName,
            email: pEmail,
            phone: pPhone || null,
            temporaryPassword: pPass || null,
          },
          secondaryAdmin: {
            fullName: sName,
            email: sEmail,
            phone: sPhone || null,
            temporaryPassword: sPass || null,
          },
        },
      });
      setCreateOpen(false);
      setProvisionResult(res);
      setName(''); setLegalName(''); setEmail(''); setPhone(''); setAddress(''); setIndustry('');
      setPName(''); setPEmail(''); setPPhone(''); setPPass('');
      setSName(''); setSEmail(''); setSPhone(''); setSPass('');
      await load();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Failed to create company.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Building2 size={20} color="var(--accent-mint)" />
          {t.navPlatformCompanies}
        </h2>
        <div className="toolbar">
          <button type="button" className="btn btn-outline btn-sm" onClick={load}>
            <RefreshCw size={15} />
            {t.refresh}
          </button>
          <button type="button" className="btn btn-primary btn-sm" onClick={() => setCreateOpen(true)}>
            <Plus size={15} />
            {t.createCompanyManual}
          </button>
        </div>
      </div>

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
            style={{ width: 180 }}
            value={status}
            onChange={(e) => {
              setPage(1);
              setStatus(e.target.value as CompanyStatus | '');
            }}
          >
            <option value="">{t.all}</option>
            <option value="Active">{t.statusActive}</option>
            <option value="Suspended">{t.statusSuspended}</option>
            <option value="Deactivated">{t.statusDeactivated}</option>
            <option value="Pending">{t.statusPending}</option>
          </select>
        </div>

        <ErrorBanner message={error} />

        {loading ? (
          <LoadingState />
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t.companyName}</th>
                  <th>{t.status}</th>
                  <th>{t.navPlatformAdmins}</th>
                  <th>{t.activeEmployees}</th>
                  <th>{t.presentToday}</th>
                  <th>{t.lateToday}</th>
                  <th>{t.createdAt}</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {items.map((c) => (
                  <tr key={c.id}>
                    <td>
                      <strong>{c.name}</strong>
                      <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>{c.email}</div>
                    </td>
                    <td><StatusBadge status={c.status} /></td>
                    <td>{c.adminCount} / 2</td>
                    <td>{c.activeEmployees} / {c.totalEmployees}</td>
                    <td>{c.presentToday}</td>
                    <td>{c.lateToday}</td>
                    <td className="mono">{new Date(c.createdAtUtc).toLocaleDateString()}</td>
                    <td>
                      <Link to={`/platform/companies/${c.id}`} className="btn btn-outline btn-sm">
                        {t.viewDetails}
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>

      <Modal open={createOpen} title={t.createCompanyManual} onClose={() => setCreateOpen(false)}>
        <form onSubmit={handleManualCreate} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <ErrorBanner message={formError} />
          <div className="form-grid">
            <div className="field">
              <label>{t.companyName} *</label>
              <input className="input" required value={name} onChange={(e) => setName(e.target.value)} />
            </div>
            <div className="field">
              <label>{t.legalName}</label>
              <input className="input" value={legalName} onChange={(e) => setLegalName(e.target.value)} />
            </div>
            <div className="field">
              <label>{t.companyEmail} *</label>
              <input className="input" type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
            </div>
            <div className="field">
              <label>{t.companyPhone}</label>
              <input className="input" value={phone} onChange={(e) => setPhone(e.target.value)} />
            </div>
            <div className="field">
              <label>{t.industry}</label>
              <input className="input" value={industry} onChange={(e) => setIndustry(e.target.value)} />
            </div>
            <div className="field">
              <label>{t.timeZone}</label>
              <select className="select" value={timeZoneId} onChange={(e) => setTimeZoneId(e.target.value)}>
                <option value="Africa/Cairo">Africa/Cairo</option>
                <option value="Asia/Riyadh">Asia/Riyadh</option>
                <option value="Asia/Dubai">Asia/Dubai</option>
                <option value="Asia/Amman">Asia/Amman</option>
                <option value="Asia/Kuwait">Asia/Kuwait</option>
                <option value="UTC">UTC</option>
              </select>
            </div>
          </div>
          <div className="field">
            <label>{t.address}</label>
            <input className="input" value={address} onChange={(e) => setAddress(e.target.value)} />
          </div>

          <div className="card" style={{ padding: 12 }}>
            <strong style={{ display: 'block', marginBottom: 8 }}>{t.primaryAdminInfo}</strong>
            <div className="form-grid">
              <div className="field">
                <label>{t.adminName} *</label>
                <input className="input" required value={pName} onChange={(e) => setPName(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.adminEmail} *</label>
                <input className="input" type="email" required value={pEmail} onChange={(e) => setPEmail(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.adminPhone}</label>
                <input className="input" value={pPhone} onChange={(e) => setPPhone(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.tempPasswordOptional}</label>
                <input className="input" type="password" value={pPass} onChange={(e) => setPPass(e.target.value)} />
              </div>
            </div>
          </div>

          <div className="card" style={{ padding: 12 }}>
            <strong style={{ display: 'block', marginBottom: 8 }}>{t.secondaryAdminInfo}</strong>
            <div className="form-grid">
              <div className="field">
                <label>{t.adminName} *</label>
                <input className="input" required value={sName} onChange={(e) => setSName(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.adminEmail} *</label>
                <input className="input" type="email" required value={sEmail} onChange={(e) => setSEmail(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.adminPhone}</label>
                <input className="input" value={sPhone} onChange={(e) => setSPhone(e.target.value)} />
              </div>
              <div className="field">
                <label>{t.tempPasswordOptional}</label>
                <input className="input" type="password" value={sPass} onChange={(e) => setSPass(e.target.value)} />
              </div>
            </div>
          </div>

          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setCreateOpen(false)}>
              {t.cancel}
            </button>
            <button type="submit" className="btn btn-primary" disabled={busy}>
              {t.create}
            </button>
          </div>
        </form>
      </Modal>

      <ProvisionResultModal result={provisionResult} onClose={() => setProvisionResult(null)} />
    </>
  );
};
