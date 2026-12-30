import React, { useCallback, useEffect, useState } from 'react';
import { Calculator, Download, Edit3, Lock, RefreshCw, Wallet } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError, downloadAuthorizedFile } from '../../lib/apiClient';
import type { LateDeductionMode, PagedResult, PayrollItemDto, PayrollRuleDto, PayrollRunDto, SalaryProfileDto } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, StatusBadge } from '../../components/UiComponents';

export const CompanyPayrollPage: React.FC = () => {
  const { t } = usePreferences();
  const now = new Date();
  const [tab, setTab] = useState<'run' | 'salaries' | 'rules'>('run');
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [run, setRun] = useState<PayrollRunDto | null>(null);
  const [salaries, setSalaries] = useState<SalaryProfileDto[]>([]);
  const [rules, setRules] = useState<PayrollRuleDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [salTarget, setSalTarget] = useState<SalaryProfileDto | null>(null);
  const [baseSalary, setBaseSalary] = useState('0');
  const [currency, setCurrency] = useState('EGP');
  const [effectiveFrom, setEffectiveFrom] = useState(() => new Date().toISOString().slice(0, 10));

  const [adjTarget, setAdjTarget] = useState<PayrollItemDto | null>(null);
  const [adjBonus, setAdjBonus] = useState('0');
  const [adjDed, setAdjDed] = useState('0');
  const [adjReason, setAdjReason] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [rulesRes, salRes] = await Promise.all([
        apiRequest<PayrollRuleDto>('/api/v1/admin/payroll/rules'),
        apiRequest<PagedResult<SalaryProfileDto>>('/api/v1/admin/payroll/salaries?page=1&pageSize=100'),
      ]);
      setRules(rulesRes);
      setSalaries(salRes.items);

      try {
        const runRes = await apiRequest<PayrollRunDto>(`/api/v1/admin/payroll/runs/${year}/${month}`);
        setRun(runRes);
      } catch (err) {
        if (err instanceof ApiError && err.status === 404) {
          setRun(null);
        } else {
          throw err;
        }
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load payroll.');
    } finally {
      setLoading(false);
    }
  }, [year, month]);

  useEffect(() => {
    load();
  }, [load]);

  const generateDraft = async () => {
    setBusy(true);
    setError(null);
    try {
      const res = await apiRequest<PayrollRunDto>(`/api/v1/admin/payroll/runs/${year}/${month}/generate`, { method: 'POST' });
      setRun(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Generate failed.');
    } finally {
      setBusy(false);
    }
  };

  const lockMonth = async () => {
    setBusy(true);
    setError(null);
    try {
      const res = await apiRequest<PayrollRunDto>(`/api/v1/admin/payroll/runs/${year}/${month}/lock`, { method: 'POST' });
      setRun(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Lock failed.');
    } finally {
      setBusy(false);
    }
  };

  const saveSalary = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!salTarget) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/payroll/salaries/${salTarget.userId}`, {
        method: 'PUT',
        body: { baseSalary: Number(baseSalary), currency, effectiveFrom },
      });
      setSalTarget(null);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Save failed.');
    } finally {
      setBusy(false);
    }
  };

  const saveAdjustment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!adjTarget) return;
    setBusy(true);
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/payroll/items/${adjTarget.id}/adjustment`, {
        method: 'PUT',
        body: { manualBonus: Number(adjBonus), manualDeduction: Number(adjDed), reason: adjReason || null },
      });
      setAdjTarget(null);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Adjustment failed.');
    } finally {
      setBusy(false);
    }
  };

  const saveRules = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!rules) return;
    setBusy(true);
    setError(null);
    try {
      const res = await apiRequest<PayrollRuleDto>('/api/v1/admin/payroll/rules', {
        method: 'PUT',
        body: {
          dailyDivisor: Number(rules.dailyDivisor),
          standardDailyHours: Number(rules.standardDailyHours),
          lateDeductionMode: rules.lateDeductionMode,
          lateDeductionValue: Number(rules.lateDeductionValue),
          absenceDeductionFactor: Number(rules.absenceDeductionFactor),
          unpaidLeaveDeductionFactor: Number(rules.unpaidLeaveDeductionFactor),
          overtimeThresholdMinutes: Number(rules.overtimeThresholdMinutes),
          overtimeRateMultiplier: Number(rules.overtimeRateMultiplier),
        },
      });
      setRules(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Update rules failed.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Wallet size={20} color="var(--accent-mint)" />
          {t.navCompanyPayroll}
        </h2>
        <div className="toolbar">
          <input className="input" style={{ width: 92 }} type="number" min={2020} max={2100} value={year} onChange={(e) => setYear(Number(e.target.value))} />
          <select className="select" style={{ width: 84 }} value={month} onChange={(e) => setMonth(Number(e.target.value))}>
            {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => (
              <option key={m} value={m}>{String(m).padStart(2, '0')}</option>
            ))}
          </select>
          <button type="button" className="btn btn-outline btn-sm" onClick={load}><RefreshCw size={15} />{t.refresh}</button>
        </div>
      </div>

      <div className="tabs">
        <button type="button" className={`btn btn-sm ${tab === 'run' ? 'btn-primary' : 'btn-outline'}`} onClick={() => setTab('run')}>{t.payrollRunTab}</button>
        <button type="button" className={`btn btn-sm ${tab === 'salaries' ? 'btn-primary' : 'btn-outline'}`} onClick={() => setTab('salaries')}>{t.payrollSalariesTab}</button>
        <button type="button" className={`btn btn-sm ${tab === 'rules' ? 'btn-primary' : 'btn-outline'}`} onClick={() => setTab('rules')}>{t.payrollRulesTab}</button>
      </div>

      <ErrorBanner message={error} />

      {loading ? (
        <LoadingState />
      ) : tab === 'run' ? (
        <div className="card">
          <div className="card-header">
            <div className="toolbar">
              <strong className="mono">{year}-{String(month).padStart(2, '0')}</strong>
              {run && <StatusBadge status={run.status} />}
            </div>
            <div className="toolbar">
              {run?.status !== 'Locked' && (
                <button type="button" className="btn btn-primary btn-sm" disabled={busy} onClick={generateDraft}>
                  <Calculator size={15} />
                  {t.generateDraft}
                </button>
              )}
              {run && run.status === 'Draft' && (
                <button type="button" className="btn btn-danger btn-sm" disabled={busy} onClick={lockMonth}>
                  <Lock size={15} />
                  {t.lockMonth}
                </button>
              )}
              {run && (
                <button
                  type="button"
                  className="btn btn-outline btn-sm"
                  onClick={() => downloadAuthorizedFile(`/api/v1/admin/payroll/runs/${year}/${month}/export`, `hader-payroll-${year}-${month}.xlsx`)}
                >
                  <Download size={15} />
                  {t.exportExcel}
                </button>
              )}
            </div>
          </div>

          {!run || run.items.length === 0 ? (
            <EmptyState />
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>{t.fullName}</th>
                    <th>Base</th>
                    <th>Late Ded</th>
                    <th>Absence Ded</th>
                    <th>Overtime</th>
                    <th>{t.manualBonus}</th>
                    <th>{t.manualDeduction}</th>
                    <th>{t.netSalary}</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {run.items.map((item) => (
                    <tr key={item.id}>
                      <td><strong>{item.employeeName}</strong></td>
                      <td className="mono">{item.baseSalary} {item.currency}</td>
                      <td className="mono">{item.lateDeduction}</td>
                      <td className="mono">{item.absenceDeduction}</td>
                      <td className="mono">{item.overtimeAmount}</td>
                      <td className="mono">{item.manualBonus}</td>
                      <td className="mono">{item.manualDeduction}</td>
                      <td className="mono"><strong>{item.netSalary} {item.currency}</strong></td>
                      <td>
                        {run.status === 'Draft' && (
                          <button
                            type="button"
                            className="btn btn-outline btn-sm"
                            onClick={() => {
                              setAdjTarget(item);
                              setAdjBonus(String(item.manualBonus));
                              setAdjDed(String(item.manualDeduction));
                              setAdjReason(item.manualAdjustmentReason || '');
                            }}
                          >
                            <Edit3 size={14} />
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      ) : tab === 'salaries' ? (
        <div className="card">
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>{t.fullName}</th>
                  <th>{t.jobTitle}</th>
                  <th>Base Salary</th>
                  <th>Effective From</th>
                  <th>{t.actions}</th>
                </tr>
              </thead>
              <tbody>
                {salaries.map((s) => (
                  <tr key={s.userId}>
                    <td><strong>{s.employeeName}</strong></td>
                    <td>{s.jobTitle || '—'}</td>
                    <td className="mono">{s.baseSalary} {s.currency}</td>
                    <td className="mono">{s.effectiveFrom || '—'}</td>
                    <td>
                      <button
                        type="button"
                        className="btn btn-outline btn-sm"
                        onClick={() => {
                          setSalTarget(s);
                          setBaseSalary(String(s.baseSalary));
                          setCurrency(s.currency || 'EGP');
                          setEffectiveFrom(s.effectiveFrom || new Date().toISOString().slice(0, 10));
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
        </div>
      ) : rules ? (
        <form onSubmit={saveRules} className="card" style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div className="form-grid">
            <div className="field"><label>Daily Divisor</label><input className="input" type="number" step="0.01" value={rules.dailyDivisor} onChange={(e) => setRules({ ...rules, dailyDivisor: Number(e.target.value) })} /></div>
            <div className="field"><label>Standard Daily Hours</label><input className="input" type="number" step="0.5" value={rules.standardDailyHours} onChange={(e) => setRules({ ...rules, standardDailyHours: Number(e.target.value) })} /></div>
            <div className="field">
              <label>Late Deduction Mode</label>
              <select className="select" value={rules.lateDeductionMode} onChange={(e) => setRules({ ...rules, lateDeductionMode: e.target.value as LateDeductionMode })}>
                <option value="None">None</option>
                <option value="PerMinuteProportional">PerMinuteProportional</option>
                <option value="FixedPerMinute">FixedPerMinute</option>
                <option value="GraceExcludedProportional">GraceExcludedProportional</option>
              </select>
            </div>
            <div className="field"><label>Late Deduction Value</label><input className="input" type="number" step="0.01" value={rules.lateDeductionValue} onChange={(e) => setRules({ ...rules, lateDeductionValue: Number(e.target.value) })} /></div>
            <div className="field"><label>Absence Factor</label><input className="input" type="number" step="0.1" value={rules.absenceDeductionFactor} onChange={(e) => setRules({ ...rules, absenceDeductionFactor: Number(e.target.value) })} /></div>
            <div className="field"><label>Unpaid Leave Factor</label><input className="input" type="number" step="0.1" value={rules.unpaidLeaveDeductionFactor} onChange={(e) => setRules({ ...rules, unpaidLeaveDeductionFactor: Number(e.target.value) })} /></div>
            <div className="field"><label>Overtime Threshold (min)</label><input className="input" type="number" value={rules.overtimeThresholdMinutes} onChange={(e) => setRules({ ...rules, overtimeThresholdMinutes: Number(e.target.value) })} /></div>
            <div className="field"><label>Overtime Rate Multiplier</label><input className="input" type="number" step="0.1" value={rules.overtimeRateMultiplier} onChange={(e) => setRules({ ...rules, overtimeRateMultiplier: Number(e.target.value) })} /></div>
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      ) : null}

      <Modal open={Boolean(salTarget)} title={t.payrollSalariesTab} onClose={() => setSalTarget(null)}>
        <form onSubmit={saveSalary} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div><strong>{salTarget?.employeeName}</strong></div>
          <div className="field"><label>Base Salary</label><input className="input" type="number" step="0.01" min="0" required value={baseSalary} onChange={(e) => setBaseSalary(e.target.value)} /></div>
          <div className="field"><label>Currency</label><input className="input" required maxLength={10} value={currency} onChange={(e) => setCurrency(e.target.value)} /></div>
          <div className="field"><label>Effective From</label><input className="input" type="date" required value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setSalTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(adjTarget)} title={adjTarget?.employeeName || ''} onClose={() => setAdjTarget(null)}>
        <form onSubmit={saveAdjustment} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>{t.manualBonus}</label><input className="input" type="number" step="0.01" min="0" required value={adjBonus} onChange={(e) => setAdjBonus(e.target.value)} /></div>
          <div className="field"><label>{t.manualDeduction}</label><input className="input" type="number" step="0.01" min="0" required value={adjDed} onChange={(e) => setAdjDed(e.target.value)} /></div>
          <div className="field"><label>{t.reason}</label><textarea className="textarea" rows={2} value={adjReason} onChange={(e) => setAdjReason(e.target.value)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setAdjTarget(null)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
