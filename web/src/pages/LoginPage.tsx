import React, { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Globe, Lock, LogIn, Moon, Sun } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';
import { ApiError } from '../lib/apiClient';
import { ErrorBanner } from '../components/UiComponents';

export const LoginPage: React.FC = () => {
  const { isAuthenticated, user, pendingOnboardingToken, login, completeOnboardingPassword, clearOnboarding } = useAuth();
  const { t, theme, toggleLang, toggleTheme } = usePreferences();
  const navigate = useNavigate();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [newPwd, setNewPwd] = useState('');
  const [confirmPwd, setConfirmPwd] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (isAuthenticated && user) {
      if (user.role === 'PlatformSuperAdmin') {
        navigate('/platform/dashboard', { replace: true });
      } else if (user.role === 'Admin') {
        navigate('/company/dashboard', { replace: true });
      }
    }
  }, [isAuthenticated, user, navigate]);

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await login(email, password);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Login failed.');
    } finally {
      setBusy(false);
    }
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    if (newPwd !== confirmPwd) {
      setError(t.passwordMismatch);
      return;
    }
    setBusy(true);
    try {
      await completeOnboardingPassword(newPwd);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Password change failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="auth-page">
      <div className="auth-card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <img src="/hader-logo.png" alt="Hader" className="brand-logo" />
            <div>
              <div style={{ fontWeight: 800, fontSize: '1.1rem' }}>{t.appName}</div>
              <div style={{ fontSize: '0.78rem', color: 'var(--accent-mint)' }}>Multi-Tenant Attendance</div>
            </div>
          </div>
          <div className="toolbar">
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleLang}>
              <Globe size={14} />
              {t.langSwitch}
            </button>
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleTheme}>
              {theme === 'dark' ? <Sun size={14} /> : <Moon size={14} />}
            </button>
          </div>
        </div>

        {!pendingOnboardingToken ? (
          <form onSubmit={handleLogin} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div>
              <h1 style={{ margin: '0 0 4px', fontSize: '1.35rem', fontWeight: 800 }}>{t.loginTitle}</h1>
              <p style={{ margin: 0, color: 'var(--text-secondary)', fontSize: '0.88rem' }}>{t.loginSubtitle}</p>
            </div>

            <ErrorBanner message={error} />

            <div className="field">
              <label>{t.email}</label>
              <input
                className="input"
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="admin@company.com"
                autoComplete="email"
              />
            </div>

            <div className="field">
              <label>{t.password}</label>
              <input
                className="input"
                type="password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                autoComplete="current-password"
              />
            </div>

            <button type="submit" className="btn btn-primary" disabled={busy} style={{ marginTop: 4 }}>
              <LogIn size={16} />
              {busy ? t.signingIn : t.signIn}
            </button>

            <div style={{ textAlign: 'center', marginTop: 8, paddingTop: 14, borderTop: '1px solid var(--border)' }}>
              <Link to="/register-company" style={{ color: 'var(--accent-mint)', fontWeight: 700, fontSize: '0.9rem' }}>
                {t.registerCompanyLink}
              </Link>
            </div>
          </form>
        ) : (
          <form onSubmit={handleChangePassword} style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <div>
              <h1 style={{ margin: '0 0 4px', fontSize: '1.25rem', fontWeight: 800 }}>{t.mustChangePwdTitle}</h1>
              <p style={{ margin: 0, color: 'var(--text-secondary)', fontSize: '0.85rem' }}>{t.mustChangePwdSubtitle}</p>
              <p style={{ margin: '6px 0 0', color: 'var(--accent-mint)', fontSize: '0.8rem' }}>{t.passwordRules}</p>
            </div>

            <ErrorBanner message={error} />

            <div className="field">
              <label>{t.newPassword}</label>
              <input
                className="input"
                type="password"
                required
                minLength={8}
                value={newPwd}
                onChange={(e) => setNewPwd(e.target.value)}
              />
            </div>

            <div className="field">
              <label>{t.confirmPassword}</label>
              <input
                className="input"
                type="password"
                required
                minLength={8}
                value={confirmPwd}
                onChange={(e) => setConfirmPwd(e.target.value)}
              />
            </div>

            <div className="toolbar" style={{ justifyContent: 'space-between' }}>
              <button type="button" className="btn btn-outline" onClick={clearOnboarding}>
                {t.backToLogin}
              </button>
              <button type="submit" className="btn btn-primary" disabled={busy}>
                <Lock size={15} />
                {t.savePasswordAndContinue}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
};
