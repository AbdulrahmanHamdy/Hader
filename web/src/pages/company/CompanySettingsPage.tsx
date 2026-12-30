import React, { useCallback, useEffect, useState } from 'react';
import { Calendar, Plus, RefreshCw, Settings, Trash2 } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import type { CompanySettingsDto, HolidayDto } from '../../types/api';
import { ErrorBanner, LoadingState } from '../../components/UiComponents';

const WEEKDAYS = [
  { val: 0, label: 'Sun' },
  { val: 1, label: 'Mon' },
  { val: 2, label: 'Tue' },
  { val: 3, label: 'Wed' },
  { val: 4, label: 'Thu' },
  { val: 5, label: 'Fri' },
  { val: 6, label: 'Sat' },
];

export const CompanySettingsPage: React.FC = () => {
  const { t } = usePreferences();
  const [form, setForm] = useState<CompanySettingsDto | null>(null);
  const [holidays, setHolidays] = useState<HolidayDto[]>([]);
  const [hDate, setHDate] = useState('');
  const [hName, setHName] = useState('');
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [savedMsg, setSavedMsg] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [s, h] = await Promise.all([
        apiRequest<CompanySettingsDto>('/api/v1/admin/settings'),
        apiRequest<HolidayDto[]>('/api/v1/admin/holidays'),
      ]);
      setForm(s);
      setHolidays(h);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load settings.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const toggleDay = (d: number) => {
    if (!form) return;
    const exists = form.weekendDays.includes(d);
    const next = exists ? form.weekendDays.filter((x) => x !== d) : [...form.weekendDays, d].sort();
    setForm({ ...form, weekendDays: next });
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!form) return;
    setBusy(true);
    setError(null);
    setSavedMsg(null);
    try {
      const normalizeTime = (v: string) => (v.length === 5 ? `${v}:00` : v);
      const res = await apiRequest<CompanySettingsDto>('/api/v1/admin/settings', {
        method: 'PUT',
        body: {
          companyName: form.companyName,
          officeLatitude: Number(form.officeLatitude),
          officeLongitude: Number(form.officeLongitude),
          allowedRadiusMeters: Number(form.allowedRadiusMeters),
          maxAccuracyMeters: Number(form.maxAccuracyMeters),
          workStartTime: normalizeTime(form.workStartTime),
          workEndTime: normalizeTime(form.workEndTime),
          lateGraceMinutes: Number(form.lateGraceMinutes),
          weekendDays: form.weekendDays,
          timeZoneId: form.timeZoneId,
          correctionMaxDaysBack: Number(form.correctionMaxDaysBack),
        },
      });
      setForm(res);
      setSavedMsg(t.save);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to save settings.');
    } finally {
      setBusy(false);
    }
  };

  const addHoliday = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await apiRequest('/api/v1/admin/holidays', {
        method: 'POST',
        body: { date: hDate, name: hName },
      });
      setHDate('');
      setHName('');
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to add holiday.');
    } finally {
      setBusy(false);
    }
  };

  const deleteHoliday = async (id: string) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/holidays/${id}`, { method: 'DELETE' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Delete failed.');
    }
  };

  if (loading && !form) return <LoadingState />;

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Settings size={20} color="var(--accent-mint)" />
          {t.navCompanySettings}
        </h2>
        <button type="button" className="btn btn-outline btn-sm" onClick={load}><RefreshCw size={15} />{t.refresh}</button>
      </div>

      <ErrorBanner message={error} />
      {savedMsg && <div className="alert alert-success">{savedMsg}</div>}

      {form && (
        <form onSubmit={handleSave} className="card" style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <h3 className="card-title">{t.officeLocationSettings}</h3>
          <div className="form-grid">
            <div className="field"><label>{t.companyName}</label><input className="input" required value={form.companyName} onChange={(e) => setForm({ ...form, companyName: e.target.value })} /></div>
            <div className="field"><label>{t.timeZone}</label><input className="input" required value={form.timeZoneId} onChange={(e) => setForm({ ...form, timeZoneId: e.target.value })} /></div>
            <div className="field"><label>{t.latitude}</label><input className="input" type="number" step="0.000001" required value={form.officeLatitude} onChange={(e) => setForm({ ...form, officeLatitude: Number(e.target.value) })} /></div>
            <div className="field"><label>{t.longitude}</label><input className="input" type="number" step="0.000001" required value={form.officeLongitude} onChange={(e) => setForm({ ...form, officeLongitude: Number(e.target.value) })} /></div>
            <div className="field"><label>{t.radiusMeters}</label><input className="input" type="number" min={10} max={5000} required value={form.allowedRadiusMeters} onChange={(e) => setForm({ ...form, allowedRadiusMeters: Number(e.target.value) })} /></div>
            <div className="field"><label>{t.maxAccuracyMeters}</label><input className="input" type="number" min={5} max={500} required value={form.maxAccuracyMeters} onChange={(e) => setForm({ ...form, maxAccuracyMeters: Number(e.target.value) })} /></div>
            <div className="field"><label>{t.workStart}</label><input className="input" type="time" required value={form.workStartTime.slice(0, 5)} onChange={(e) => setForm({ ...form, workStartTime: `${e.target.value}:00` })} /></div>
            <div className="field"><label>{t.workEnd}</label><input className="input" type="time" required value={form.workEndTime.slice(0, 5)} onChange={(e) => setForm({ ...form, workEndTime: `${e.target.value}:00` })} /></div>
            <div className="field"><label>{t.graceMinutes}</label><input className="input" type="number" min={0} max={180} required value={form.lateGraceMinutes} onChange={(e) => setForm({ ...form, lateGraceMinutes: Number(e.target.value) })} /></div>
            <div className="field"><label>{t.correctionWindowDays}</label><input className="input" type="number" min={1} max={90} required value={form.correctionMaxDaysBack} onChange={(e) => setForm({ ...form, correctionMaxDaysBack: Number(e.target.value) })} /></div>
          </div>

          <div>
            <label style={{ display: 'block', marginBottom: 8, fontSize: '0.84rem', fontWeight: 600 }}>{t.weekendDays}</label>
            <div className="toolbar">
              {WEEKDAYS.map((d) => (
                <button
                  key={d.val}
                  type="button"
                  className={`btn btn-sm ${form.weekendDays.includes(d.val) ? 'btn-primary' : 'btn-outline'}`}
                  onClick={() => toggleDay(d.val)}
                >
                  {d.label}
                </button>
              ))}
            </div>
          </div>

          <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      )}

      <div className="card">
        <div className="card-header">
          <h3 className="card-title" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <Calendar size={18} color="var(--accent-mint)" />
            {t.holidays}
          </h3>
        </div>
        <form onSubmit={addHoliday} className="toolbar" style={{ marginBottom: 14 }}>
          <input className="input" style={{ width: 170 }} type="date" required value={hDate} onChange={(e) => setHDate(e.target.value)} />
          <input className="input" style={{ flex: 1, minWidth: 180 }} placeholder="Holiday Name" required value={hName} onChange={(e) => setHName(e.target.value)} />
          <button type="submit" className="btn btn-primary btn-sm" disabled={busy}><Plus size={15} />{t.addHoliday}</button>
        </form>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>{t.workDate}</th>
                <th>{t.fullName}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {holidays.map((h) => (
                <tr key={h.id}>
                  <td className="mono">{h.date}</td>
                  <td>{h.name}</td>
                  <td style={{ textAlign: 'end' }}>
                    <button type="button" className="btn btn-danger btn-sm" onClick={() => deleteHoliday(h.id)}>
                      <Trash2 size={14} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </>
  );
};
