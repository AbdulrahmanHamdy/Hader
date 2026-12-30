import React, { useCallback, useEffect, useState } from 'react';
import { Download, FileSpreadsheet, RefreshCw } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError, downloadAuthorizedFile } from '../../lib/apiClient';
import type { EmployeeMonthlyReportDto } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState } from '../../components/UiComponents';

export const CompanyReportsPage: React.FC = () => {
  const { t } = usePreferences();
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [rows, setRows] = useState<EmployeeMonthlyReportDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<EmployeeMonthlyReportDto[]>(
        `/api/v1/admin/reports/monthly?year=${year}&month=${month}`
      );
      setRows(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load monthly report.');
    } finally {
      setLoading(false);
    }
  }, [year, month]);

  useEffect(() => {
    load();
  }, [load]);

  const handleExport = async () => {
    setError(null);
    try {
      await downloadAuthorizedFile(
        `/api/v1/admin/reports/monthly/export?year=${year}&month=${month}`,
        `hader-attendance-${year}-${String(month).padStart(2, '0')}.xlsx`
      );
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Export failed.');
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <FileSpreadsheet size={20} color="var(--accent-mint)" />
          {t.navCompanyReports}
        </h2>
        <div className="toolbar">
          <input className="input" style={{ width: 96 }} type="number" min={2020} max={2100} value={year} onChange={(e) => setYear(Number(e.target.value))} />
          <select className="select" style={{ width: 90 }} value={month} onChange={(e) => setMonth(Number(e.target.value))}>
            {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => (
              <option key={m} value={m}>{String(m).padStart(2, '0')}</option>
            ))}
          </select>
          <button type="button" className="btn btn-outline btn-sm" onClick={load}><RefreshCw size={15} />{t.refresh}</button>
          <button type="button" className="btn btn-primary btn-sm" onClick={handleExport}><Download size={15} />{t.exportExcel}</button>
        </div>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        {loading ? (
          <LoadingState />
        ) : rows.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t.fullName}</th>
                  <th>Expected</th>
                  <th>{t.presentToday}</th>
                  <th>{t.absentToday}</th>
                  <th>{t.lateMinutes}</th>
                  <th>{t.workedMinutes}</th>
                  <th>Missing Out</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={r.employeeId}>
                    <td>
                      <strong>{r.fullName}</strong>
                      <div className="mono" style={{ color: 'var(--text-secondary)' }}>{r.email}</div>
                    </td>
                    <td>{r.expectedWorkingDays}</td>
                    <td>{r.presentDays}</td>
                    <td>{r.absentDays}</td>
                    <td>{r.lateMinutes}</td>
                    <td>{(r.workedMinutes / 60).toFixed(1)} h</td>
                    <td>{r.missingCheckOutDays}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </>
  );
};
