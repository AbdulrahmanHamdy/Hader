import React from 'react';
import { CheckCircle2, Copy } from 'lucide-react';
import { usePreferences } from '../context/PreferencesContext';
import type { CompanyProvisionResult } from '../types/api';
import { Modal } from './UiComponents';

export const ProvisionResultModal: React.FC<{
  result: CompanyProvisionResult | null;
  onClose: () => void;
}> = ({ result, onClose }) => {
  const { t } = usePreferences();

  const copyText = (val: string) => {
    navigator.clipboard.writeText(val).catch(() => {});
  };

  return (
    <Modal open={Boolean(result)} title={t.provisionedCredsTitle} onClose={onClose}>
      {result && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div className="alert alert-success">
            <CheckCircle2 size={18} />
            <span>{result.company.name} — {t.statusActive}</span>
          </div>
          <p style={{ margin: 0, fontSize: '0.86rem', color: 'var(--text-secondary)' }}>
            {t.provisionedCredsNotice}
          </p>

          {[result.primaryAdmin, result.secondaryAdmin].map((adm) => (
            <div key={adm.userId} className="card" style={{ padding: 14 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                <strong>{adm.fullName} ({adm.adminTier})</strong>
                <span className={`badge ${adm.emailDelivered ? 'badge-success' : 'badge-warning'}`}>
                  {adm.emailDelivered ? t.emailDelivered : t.emailNotConfigured}
                </span>
              </div>
              <div style={{ fontSize: '0.85rem', marginBottom: 6 }}>
                {t.email}: <span className="mono">{adm.email}</span>
              </div>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                <span className="mono" style={{ color: 'var(--accent-mint)' }}>
                  {adm.temporaryPassword}
                </span>
                <button
                  type="button"
                  className="btn btn-outline btn-sm"
                  onClick={() => copyText(`${adm.email}\n${adm.temporaryPassword}`)}
                >
                  <Copy size={14} />
                  {t.copy}
                </button>
              </div>
            </div>
          ))}

          <button type="button" className="btn btn-primary" onClick={onClose}>
            {t.close}
          </button>
        </div>
      )}
    </Modal>
  );
};
