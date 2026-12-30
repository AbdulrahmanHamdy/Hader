import React from 'react';
import { AlertCircle, ChevronLeft, ChevronRight, X } from 'lucide-react';
import { usePreferences } from '../context/PreferencesContext';

export const KpiCard: React.FC<{
  label: string;
  value: string | number;
  icon: React.ReactNode;
  accent?: 'default' | 'success' | 'warning' | 'danger';
}> = ({ label, value, icon, accent = 'default' }) => {
  const colorMap = {
    default: 'var(--accent-mint)',
    success: 'var(--success)',
    warning: 'var(--warning)',
    danger: 'var(--danger)',
  };

  return (
    <div className="kpi-card">
      <div className="kpi-top">
        <span>{label}</span>
        <span style={{ color: colorMap[accent] }}>{icon}</span>
      </div>
      <div className="kpi-value" style={{ color: accent === 'default' ? 'var(--text-primary)' : colorMap[accent] }}>
        {value}
      </div>
    </div>
  );
};

export const StatusBadge: React.FC<{ status: string }> = ({ status }) => {
  const { t } = usePreferences();
  const norm = status.toLowerCase();

  let cls = 'badge-muted';
  let label = status;

  if (norm === 'active' || norm === 'approved' || norm === 'locked') {
    cls = 'badge-success';
  } else if (norm === 'pending' || norm === 'draft') {
    cls = 'badge-warning';
  } else if (norm === 'suspended' || norm === 'rejected' || norm === 'deactivated' || norm === 'cancelled') {
    cls = 'badge-danger';
  }

  const labels: Record<string, string> = {
    pending: t.statusPending,
    active: t.statusActive,
    suspended: t.statusSuspended,
    deactivated: t.statusDeactivated,
    approved: t.statusApproved,
    rejected: t.statusRejected,
    cancelled: t.statusCancelled,
    draft: t.statusDraft,
    locked: t.statusLocked,
  };
  if (labels[norm]) label = labels[norm];

  return <span className={`badge ${cls}`}>{label}</span>;
};

export const ErrorBanner: React.FC<{ message?: string | null }> = ({ message }) => {
  if (!message) return null;
  return (
    <div className="alert alert-error">
      <AlertCircle size={18} />
      <span>{message}</span>
    </div>
  );
};

export const EmptyState: React.FC<{ message?: string }> = ({ message }) => {
  const { t } = usePreferences();
  return (
    <div style={{ padding: '36px 16px', textAlign: 'center', color: 'var(--text-secondary)' }}>
      {message || t.noData}
    </div>
  );
};

export const LoadingState: React.FC = () => {
  const { t } = usePreferences();
  return (
    <div className="card" style={{ padding: '42px', textAlign: 'center', color: 'var(--text-secondary)' }}>
      {t.loading}
    </div>
  );
};

export const Modal: React.FC<{
  open: boolean;
  title: string;
  onClose: () => void;
  children: React.ReactNode;
}> = ({ open, title, onClose, children }) => {
  if (!open) return null;
  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-card" onClick={(e) => e.stopPropagation()}>
        <div className="card-header" style={{ marginBottom: 16 }}>
          <h3 className="card-title">{title}</h3>
          <button type="button" className="btn btn-outline btn-sm" onClick={onClose} aria-label="close">
            <X size={16} />
          </button>
        </div>
        {children}
      </div>
    </div>
  );
};

export const Pagination: React.FC<{
  page: number;
  totalPages: number;
  totalCount: number;
  onPageChange: (next: number) => void;
}> = ({ page, totalPages, totalCount, onPageChange }) => {
  const { t, lang } = usePreferences();
  if (totalPages <= 1 && totalCount <= 0) return null;

  return (
    <div className="pagination">
      <span>
        {t.pageOf} {page} {t.of} {Math.max(1, totalPages)} ({totalCount})
      </span>
      <div className="toolbar">
        <button
          type="button"
          className="btn btn-outline btn-sm"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          {lang === 'ar' ? <ChevronRight size={15} /> : <ChevronLeft size={15} />}
          {t.prevPage}
        </button>
        <button
          type="button"
          className="btn btn-outline btn-sm"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          {t.nextPage}
          {lang === 'ar' ? <ChevronLeft size={15} /> : <ChevronRight size={15} />}
        </button>
      </div>
    </div>
  );
};
