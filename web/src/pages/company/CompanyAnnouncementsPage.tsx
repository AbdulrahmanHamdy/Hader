import React, { useCallback, useEffect, useState } from 'react';
import { Megaphone, Pin, Plus, RefreshCw, Trash2 } from 'lucide-react';
import { usePreferences } from '../../context/PreferencesContext';
import { apiRequest, ApiError } from '../../lib/apiClient';
import { companyInputToUtcIso, formatCompanyDateTime, toCompanyDateTimeInput } from '../../lib/time';
import type { AnnouncementDto, AnnouncementsPageDto } from '../../types/api';
import { EmptyState, ErrorBanner, LoadingState, Modal, Pagination } from '../../components/UiComponents';

export const CompanyAnnouncementsPage: React.FC = () => {
  const { t } = usePreferences();
  const [items, setItems] = useState<AnnouncementDto[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<AnnouncementDto | null>(null);
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  const [isPinned, setIsPinned] = useState(false);
  const [expiresAt, setExpiresAt] = useState('');
  const [imageFile, setImageFile] = useState<File | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiRequest<AnnouncementsPageDto>(`/api/v1/admin/announcements?includeExpired=true&page=${page}&pageSize=20`);
      setItems(res.items);
      setTotalPages(res.totalPages);
      setTotalCount(res.totalCount);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to load announcements.');
    } finally {
      setLoading(false);
    }
  }, [page]);

  useEffect(() => {
    load();
  }, [load]);

  const openNew = () => {
    setEditing(null);
    setTitle(''); setBody(''); setIsPinned(false); setExpiresAt(''); setImageFile(null);
    setFormOpen(true);
  };

  const openEdit = (item: AnnouncementDto) => {
    setEditing(item);
    setTitle(item.title);
    setBody(item.body);
    setIsPinned(item.isPinned);
    setExpiresAt(toCompanyDateTimeInput(item.expiresAtUtc));
    setImageFile(null);
    setFormOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const fd = new FormData();
      fd.append('Title', title);
      fd.append('Body', body);
      fd.append('IsPinned', String(isPinned));
      if (expiresAt) fd.append('ExpiresAtUtc', companyInputToUtcIso(expiresAt));
      if (imageFile) fd.append('Image', imageFile);

      if (editing) {
        fd.append('RemoveImage', 'false');
        await apiRequest(`/api/v1/admin/announcements/${editing.id}`, {
          method: 'PUT',
          body: fd,
          isFormData: true,
        });
      } else {
        await apiRequest('/api/v1/admin/announcements', {
          method: 'POST',
          body: fd,
          isFormData: true,
        });
      }
      setFormOpen(false);
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Failed to save announcement.');
    } finally {
      setBusy(false);
    }
  };

  const handleDelete = async (id: string) => {
    setError(null);
    try {
      await apiRequest(`/api/v1/admin/announcements/${id}`, { method: 'DELETE' });
      await load();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Delete failed.');
    }
  };

  return (
    <>
      <div className="toolbar" style={{ justifyContent: 'space-between' }}>
        <h2 style={{ margin: 0, fontSize: '1.25rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
          <Megaphone size={20} color="var(--accent-mint)" />
          {t.navCompanyAnnouncements}
        </h2>
        <div className="toolbar">
          <button type="button" className="btn btn-outline btn-sm" onClick={load}><RefreshCw size={15} />{t.refresh}</button>
          <button type="button" className="btn btn-primary btn-sm" onClick={openNew}><Plus size={15} />{t.createAnnouncement}</button>
        </div>
      </div>

      <ErrorBanner message={error} />

      <div className="card">
        {loading ? (
          <LoadingState />
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            {items.map((a) => (
              <div key={a.id} className="card" style={{ background: 'var(--bg-elevated)' }}>
                <div className="card-header" style={{ marginBottom: 6 }}>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                    {a.isPinned && <Pin size={15} color="var(--accent-mint)" />}
                    <strong>{a.title}</strong>
                  </div>
                  <div className="toolbar">
                    <button type="button" className="btn btn-outline btn-sm" onClick={() => openEdit(a)}>{t.edit}</button>
                    <button type="button" className="btn btn-danger btn-sm" onClick={() => handleDelete(a.id)}>
                      <Trash2 size={14} />
                      {t.delete}
                    </button>
                  </div>
                </div>
                <p style={{ margin: '0 0 8px', whiteSpace: 'pre-wrap' }}>{a.body}</p>
                <div className="mono" style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>
                  {a.createdByName} • {formatCompanyDateTime(a.createdAtUtc)}
                  {a.expiresAtUtc ? ` • ${t.expiresAt}: ${formatCompanyDateTime(a.expiresAtUtc)}` : ''}
                </div>
              </div>
            ))}
          </div>
        )}
        <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
      </div>

      <Modal open={formOpen} title={editing ? t.edit : t.createAnnouncement} onClose={() => setFormOpen(false)}>
        <form onSubmit={handleSave} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="field"><label>Title *</label><input className="input" required value={title} onChange={(e) => setTitle(e.target.value)} /></div>
          <div className="field"><label>Body *</label><textarea className="textarea" required rows={4} value={body} onChange={(e) => setBody(e.target.value)} /></div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <input type="checkbox" checked={isPinned} onChange={(e) => setIsPinned(e.target.checked)} />
            {t.pinned}
          </label>
          <div className="field"><label>{t.expiresAt}</label><input className="input" type="datetime-local" value={expiresAt} onChange={(e) => setExpiresAt(e.target.value)} /></div>
          <div className="field"><label>Image (optional)</label><input className="input" type="file" accept="image/png,image/jpeg" onChange={(e) => setImageFile(e.target.files?.[0] ?? null)} /></div>
          <div className="toolbar" style={{ justifyContent: 'flex-end' }}>
            <button type="button" className="btn btn-outline" onClick={() => setFormOpen(false)}>{t.cancel}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{t.save}</button>
          </div>
        </form>
      </Modal>
    </>
  );
};
