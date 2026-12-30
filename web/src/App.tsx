import React from 'react';
import { BrowserRouter, Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext';
import { PreferencesProvider } from './context/PreferencesContext';
import { ShellLayout } from './components/ShellLayout';
import { LoginPage } from './pages/LoginPage';
import { RegisterCompanyPage } from './pages/RegisterCompanyPage';
import { PlatformDashboardPage } from './pages/platform/PlatformDashboardPage';
import { PlatformCompaniesPage } from './pages/platform/PlatformCompaniesPage';
import { PlatformCompanyDetailPage } from './pages/platform/PlatformCompanyDetailPage';
import { PlatformRegistrationRequestsPage } from './pages/platform/PlatformRegistrationRequestsPage';
import { PlatformAdministratorsPage } from './pages/platform/PlatformAdministratorsPage';
import { PlatformAnalyticsPage } from './pages/platform/PlatformAnalyticsPage';
import { PlatformAuditLogsPage } from './pages/platform/PlatformAuditLogsPage';
import { PlatformSettingsPage } from './pages/platform/PlatformSettingsPage';
import { CompanyDashboardPage } from './pages/company/CompanyDashboardPage';
import { CompanyEmployeesPage } from './pages/company/CompanyEmployeesPage';
import { CompanyAttendancePage } from './pages/company/CompanyAttendancePage';
import { CompanyRequestsPage } from './pages/company/CompanyRequestsPage';
import { CompanyLeavesPage } from './pages/company/CompanyLeavesPage';
import { CompanyReportsPage } from './pages/company/CompanyReportsPage';
import { CompanyAnnouncementsPage } from './pages/company/CompanyAnnouncementsPage';
import { CompanyPayrollPage } from './pages/company/CompanyPayrollPage';
import { CompanySettingsPage } from './pages/company/CompanySettingsPage';
import { CompanyAuditLogsPage } from './pages/company/CompanyAuditLogsPage';

const RequireRole: React.FC<{ role: 'PlatformSuperAdmin' | 'Admin' }> = ({ role }) => {
  const { isAuthenticated, user } = useAuth();
  if (!isAuthenticated || !user) return <Navigate to="/login" replace />;
  if (user.role !== role) {
    return <Navigate to={user.role === 'PlatformSuperAdmin' ? '/platform/dashboard' : '/company/dashboard'} replace />;
  }
  return <Outlet />;
};

const RootRedirect: React.FC = () => {
  const { isAuthenticated, user } = useAuth();
  if (!isAuthenticated || !user) return <Navigate to="/login" replace />;
  return <Navigate to={user.role === 'PlatformSuperAdmin' ? '/platform/dashboard' : '/company/dashboard'} replace />;
};

export const App: React.FC = () => {
  return (
    <PreferencesProvider>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register-company" element={<RegisterCompanyPage />} />

            <Route element={<RequireRole role="PlatformSuperAdmin" />}>
              <Route element={<ShellLayout mode="platform" />}>
                <Route path="/platform/dashboard" element={<PlatformDashboardPage />} />
                <Route path="/platform/companies" element={<PlatformCompaniesPage />} />
                <Route path="/platform/companies/:id" element={<PlatformCompanyDetailPage />} />
                <Route path="/platform/registration-requests" element={<PlatformRegistrationRequestsPage />} />
                <Route path="/platform/administrators" element={<PlatformAdministratorsPage />} />
                <Route path="/platform/activity" element={<PlatformAuditLogsPage mode="activity" />} />
                <Route path="/platform/analytics" element={<PlatformAnalyticsPage />} />
                <Route path="/platform/audit-logs" element={<PlatformAuditLogsPage mode="audit" />} />
                <Route path="/platform/settings" element={<PlatformSettingsPage />} />
              </Route>
            </Route>

            <Route element={<RequireRole role="Admin" />}>
              <Route element={<ShellLayout mode="company" />}>
                <Route path="/company/dashboard" element={<CompanyDashboardPage />} />
                <Route path="/company/employees" element={<CompanyEmployeesPage />} />
                <Route path="/company/attendance" element={<CompanyAttendancePage />} />
                <Route path="/company/requests" element={<CompanyRequestsPage />} />
                <Route path="/company/leaves" element={<CompanyLeavesPage />} />
                <Route path="/company/reports" element={<CompanyReportsPage />} />
                <Route path="/company/announcements" element={<CompanyAnnouncementsPage />} />
                <Route path="/company/payroll" element={<CompanyPayrollPage />} />
                <Route path="/company/settings" element={<CompanySettingsPage />} />
                <Route path="/company/audit-logs" element={<CompanyAuditLogsPage />} />
              </Route>
            </Route>

            <Route path="*" element={<RootRedirect />} />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </PreferencesProvider>
  );
};

export default App;
