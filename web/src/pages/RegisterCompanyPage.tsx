import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { Building2, CheckCircle2, Globe, Moon, Send, Sun } from 'lucide-react';
import { usePreferences } from '../context/PreferencesContext';
import { apiRequest, ApiError } from '../lib/apiClient';
import type { PublicRegistrationReceipt } from '../types/api';
import { ErrorBanner } from '../components/UiComponents';

export const RegisterCompanyPage: React.FC = () => {
  const { t, theme, toggleLang, toggleTheme } = usePreferences();

  const [companyName, setCompanyName] = useState('');
  const [legalName, setLegalName] = useState('');
  const [companyEmail, setCompanyEmail] = useState('');
  const [companyPhone, setCompanyPhone] = useState('');
  const [address, setAddress] = useState('');
  const [industry, setIndustry] = useState('');
  const [notes, setNotes] = useState('');

  const [primaryName, setPrimaryName] = useState('');
  const [primaryEmail, setPrimaryEmail] = useState('');
  const [primaryPhone, setPrimaryPhone] = useState('');

  const [secondaryName, setSecondaryName] = useState('');
  const [secondaryEmail, setSecondaryEmail] = useState('');
  const [secondaryPhone, setSecondaryPhone] = useState('');

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [receipt, setReceipt] = useState<PublicRegistrationReceipt | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const res = await apiRequest<PublicRegistrationReceipt>('/api/v1/public/company-registrations', {
        method: 'POST',
        skipAuth: true,
        body: {
          companyName,
          legalName: legalName || null,
          companyEmail,
          companyPhone: companyPhone || null,
          address: address || null,
          industry: industry || null,
          notes: notes || null,
          primaryAdminName: primaryName,
          primaryAdminEmail: primaryEmail,
          primaryAdminPhone: primaryPhone || null,
          secondaryAdminName: secondaryName,
          secondaryAdminEmail: secondaryEmail,
          secondaryAdminPhone: secondaryPhone || null,
        },
      });
      setReceipt(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Submission failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="auth-page">
      <div className="auth-card auth-card-wide">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20, flexWrap: 'wrap', gap: 10 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <img src="/hader-logo.png" alt="Hader" className="brand-logo" />
            <div>
              <div style={{ fontWeight: 800, fontSize: '1.1rem' }}>{t.appName}</div>
              <div style={{ fontSize: '0.78rem', color: 'var(--accent-mint)' }}>Enterprise Onboarding</div>
            </div>
          </div>
          <div className="toolbar">
            <Link to="/login" className="btn btn-outline btn-sm">
              {t.backToLogin}
            </Link>
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleLang}>
              <Globe size={14} />
              {t.langSwitch}
            </button>
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleTheme}>
              {theme === 'dark' ? <Sun size={14} /> : <Moon size={14} />}
            </button>
          </div>
        </div>

        {receipt ? (
          <div style={{ padding: '24px 8px', textAlign: 'center', display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 12 }}>
            <CheckCircle2 size={48} color="var(--success)" />
            <h2 style={{ margin: 0 }}>{t.registrationSuccessTitle}</h2>
            <p style={{ margin: 0, color: 'var(--text-secondary)', maxWidth: 520 }}>{t.registrationSuccessBody}</p>
            <div className="badge badge-warning">{receipt.companyName} — {t.statusPending}</div>
            <div className="toolbar" style={{ marginTop: 10 }}>
              <button type="button" className="btn btn-outline" onClick={() => setReceipt(null)}>
                {t.submitAnother}
              </button>
              <Link to="/login" className="btn btn-primary">{t.backToLogin}</Link>
            </div>
          </div>
        ) : (
          <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 18 }}>
            <div>
              <h1 style={{ margin: '0 0 4px', fontSize: '1.35rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
                <Building2 size={22} color="var(--accent-mint)" />
                {t.registerTitle}
              </h1>
              <p style={{ margin: 0, color: 'var(--text-secondary)', fontSize: '0.88rem' }}>{t.registerSubtitle}</p>
            </div>

            <ErrorBanner message={error} />

            <div className="card">
              <h3 className="card-title" style={{ marginBottom: 12 }}>{t.companyInfo}</h3>
              <div className="form-grid">
                <div className="field">
                  <label>{t.companyName} *</label>
                  <input className="input" required value={companyName} onChange={(e) => setCompanyName(e.target.value)} />
                </div>
                <div className="field">
                  <label>{t.legalName}</label>
                  <input className="input" value={legalName} onChange={(e) => setLegalName(e.target.value)} />
                </div>
                <div className="field">
                  <label>{t.companyEmail} *</label>
                  <input className="input" type="email" required value={companyEmail} onChange={(e) => setCompanyEmail(e.target.value)} />
                </div>
                <div className="field">
                  <label>{t.companyPhone}</label>
                  <input className="input" value={companyPhone} onChange={(e) => setCompanyPhone(e.target.value)} />
                </div>
                <div className="field">
                  <label>{t.industry}</label>
                  <input className="input" value={industry} onChange={(e) => setIndustry(e.target.value)} />
                </div>
                <div className="field">
                  <label>{t.address}</label>
                  <input className="input" value={address} onChange={(e) => setAddress(e.target.value)} />
                </div>
              </div>
              <div className="field" style={{ marginTop: 12 }}>
                <label>{t.notes}</label>
                <textarea className="textarea" rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} />
              </div>
            </div>

            <div className="grid-2">
              <div className="card">
                <h3 className="card-title" style={{ marginBottom: 12 }}>{t.primaryAdminInfo}</h3>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                  <div className="field">
                    <label>{t.adminName} *</label>
                    <input className="input" required value={primaryName} onChange={(e) => setPrimaryName(e.target.value)} />
                  </div>
                  <div className="field">
                    <label>{t.adminEmail} *</label>
                    <input className="input" type="email" required value={primaryEmail} onChange={(e) => setPrimaryEmail(e.target.value)} />
                  </div>
                  <div className="field">
                    <label>{t.adminPhone}</label>
                    <input className="input" value={primaryPhone} onChange={(e) => setPrimaryPhone(e.target.value)} />
                  </div>
                </div>
              </div>

              <div className="card">
                <h3 className="card-title" style={{ marginBottom: 12 }}>{t.secondaryAdminInfo}</h3>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                  <div className="field">
                    <label>{t.adminName} *</label>
                    <input className="input" required value={secondaryName} onChange={(e) => setSecondaryName(e.target.value)} />
                  </div>
                  <div className="field">
                    <label>{t.adminEmail} *</label>
                    <input className="input" type="email" required value={secondaryEmail} onChange={(e) => setSecondaryEmail(e.target.value)} />
                  </div>
                  <div className="field">
                    <label>{t.adminPhone}</label>
                    <input className="input" value={secondaryPhone} onChange={(e) => setSecondaryPhone(e.target.value)} />
                  </div>
                </div>
              </div>
            </div>

            <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>{t.adminsRuleNote}</div>

            <button type="submit" className="btn btn-primary" disabled={busy}>
              <Send size={16} />
              {busy ? t.loading : t.submitRegistration}
            </button>
          </form>
        )}
      </div>
    </div>
  );
};
