import React, { useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import {
  Activity,
  BarChart3,
  Building2,
  CalendarCheck,
  ClipboardCheck,
  FileSpreadsheet,
  Inbox,
  LayoutDashboard,
  LogOut,
  Megaphone,
  Menu,
  Moon,
  Settings,
  ShieldCheck,
  Sun,
  Users,
  Wallet,
  Globe,
  FileText,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { usePreferences } from '../context/PreferencesContext';

interface NavEntry {
  to: string;
  label: string;
  icon: React.ReactNode;
}

export const ShellLayout: React.FC<{ mode: 'platform' | 'company' }> = ({ mode }) => {
  const { user, logout } = useAuth();
  const { t, theme, toggleLang, toggleTheme } = usePreferences();
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const navItems: NavEntry[] =
    mode === 'platform'
      ? [
          { to: '/platform/dashboard', label: t.navPlatformDashboard, icon: <LayoutDashboard size={18} /> },
          { to: '/platform/companies', label: t.navPlatformCompanies, icon: <Building2 size={18} /> },
          { to: '/platform/registration-requests', label: t.navPlatformRegistrations, icon: <Inbox size={18} /> },
          { to: '/platform/administrators', label: t.navPlatformAdmins, icon: <ShieldCheck size={18} /> },
          { to: '/platform/activity', label: t.navPlatformActivity, icon: <Activity size={18} /> },
          { to: '/platform/analytics', label: t.navPlatformAnalytics, icon: <BarChart3 size={18} /> },
          { to: '/platform/audit-logs', label: t.navPlatformAudit, icon: <FileText size={18} /> },
          { to: '/platform/settings', label: t.navPlatformSettings, icon: <Settings size={18} /> },
        ]
      : [
          { to: '/company/dashboard', label: t.navCompanyDashboard, icon: <LayoutDashboard size={18} /> },
          { to: '/company/employees', label: t.navCompanyEmployees, icon: <Users size={18} /> },
          { to: '/company/attendance', label: t.navCompanyAttendance, icon: <CalendarCheck size={18} /> },
          { to: '/company/requests', label: t.navCompanyRequests, icon: <ClipboardCheck size={18} /> },
          { to: '/company/leaves', label: t.navCompanyLeaves, icon: <Inbox size={18} /> },
          { to: '/company/reports', label: t.navCompanyReports, icon: <FileSpreadsheet size={18} /> },
          { to: '/company/announcements', label: t.navCompanyAnnouncements, icon: <Megaphone size={18} /> },
          { to: '/company/payroll', label: t.navCompanyPayroll, icon: <Wallet size={18} /> },
          { to: '/company/settings', label: t.navCompanySettings, icon: <Settings size={18} /> },
          { to: '/company/audit-logs', label: t.navCompanyAudit, icon: <FileText size={18} /> },
        ];

  return (
    <div className="app-shell">
      <div className={`sidebar-overlay ${sidebarOpen ? 'open' : ''}`} onClick={() => setSidebarOpen(false)} />

      <aside className={`sidebar ${sidebarOpen ? 'open' : ''}`}>
        <div className="brand-box">
          <img src="/hader-logo.png" alt="Hader" className="brand-logo" />
          <div>
            <div className="brand-title">{t.appName}</div>
            <div className="brand-sub">
              {mode === 'platform' ? t.appSubPlatform : user?.companyName || t.appSubCompany}
            </div>
          </div>
        </div>

        <nav className="nav-list">
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              className={({ isActive }) => `nav-item ${isActive ? 'active' : ''}`}
              onClick={() => setSidebarOpen(false)}
            >
              {item.icon}
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>

        <div style={{ borderTop: '1px solid var(--border)', paddingTop: 14, marginTop: 12 }}>
          <div style={{ fontSize: '0.85rem', fontWeight: 700, marginBottom: 2 }}>{user?.fullName}</div>
          <div style={{ fontSize: '0.76rem', color: 'var(--text-secondary)', marginBottom: 10 }}>
            {user?.email}
          </div>
          <button type="button" className="btn btn-outline btn-sm" style={{ width: '100%' }} onClick={logout}>
            <LogOut size={15} />
            {t.logout}
          </button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <button
              type="button"
              className="btn btn-outline btn-sm mobile-menu-btn"
              onClick={() => setSidebarOpen((v) => !v)}
              aria-label="menu"
            >
              <Menu size={18} />
            </button>
            <div className="topbar-title">
              {mode === 'platform' ? t.appSubPlatform : user?.companyName || t.appSubCompany}
            </div>
          </div>

          <div className="topbar-actions">
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleLang}>
              <Globe size={15} />
              {t.langSwitch}
            </button>
            <button type="button" className="btn btn-outline btn-sm" onClick={toggleTheme} aria-label="theme">
              {theme === 'dark' ? <Sun size={15} /> : <Moon size={15} />}
            </button>
          </div>
        </header>

        <main className="page-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
};
