import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, type EvidenceGrade, type WatchlistCompany } from '../api/client';

export function EvidenceIntakeModal({
  companies,
  defaultCompanyId,
  onClose,
}: {
  companies: WatchlistCompany[];
  defaultCompanyId?: string;
  onClose: () => void;
}) {
  const qc = useQueryClient();
  const [companyId, setCompanyId] = useState(defaultCompanyId ?? companies[0]?.id ?? '');
  const [oldAssumption, setOldAssumption] = useState('');
  const [newEvidence, setNewEvidence] = useState('');
  const [affectedMetric, setAffectedMetric] = useState('');
  const [grade, setGrade] = useState<EvidenceGrade>('A-');
  const [sourceUrl, setSourceUrl] = useState('');
  const [sourceDate, setSourceDate] = useState(new Date().toISOString().slice(0, 10));

  const mutation = useMutation({
    mutationFn: () =>
      api.createEvidence({
        panel: 'CompanyDesk',
        entityType: 'Company',
        entityId: companyId,
        oldAssumption,
        newEvidence,
        affectedMetric,
        grade,
        sourceUrl: sourceUrl || null,
        sourceDate: sourceDate || null,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['company', companyId] });
      onClose();
    },
  });

  return (
    <div className="modal-backdrop" role="dialog" aria-modal="true" aria-label="Log evidence update">
      <div className="modal-card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
          <h3 style={{ margin: 0 }}>Log evidence update (Old → New)</h3>
          <button className="btn btn-sm" onClick={onClose}>Close</button>
        </div>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            mutation.mutate();
          }}
          style={{ display: 'grid', gap: 10 }}
        >
          <label>
            Company
            <select className="input" value={companyId} onChange={(e) => setCompanyId(e.target.value)} required>
              {companies.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.ticker} — {c.name}
                </option>
              ))}
            </select>
          </label>
          <label>
            Old assumption
            <textarea
              className="input"
              rows={2}
              value={oldAssumption}
              onChange={(e) => setOldAssumption(e.target.value)}
              placeholder="Prior belief or consensus assumption..."
              required
            />
          </label>
          <label>
            New evidence
            <textarea
              className="input"
              rows={2}
              value={newEvidence}
              onChange={(e) => setNewEvidence(e.target.value)}
              placeholder="Filing quote, contract disclosure, or earnings update..."
              required
            />
          </label>
          <div className="grid-2">
            <label>
              Affected metric / line
              <input
                className="input"
                value={affectedMetric}
                onChange={(e) => setAffectedMetric(e.target.value)}
                placeholder="e.g. FY27 CapEx, Azure CC"
                required
              />
            </label>
            <label>
              Evidence grade
              <select className="input" value={grade} onChange={(e) => setGrade(e.target.value as EvidenceGrade)}>
                <option value="A">Grade A (Audited / Completed)</option>
                <option value="A-">Grade A- (Interim / Official)</option>
                <option value="B">Grade B (Tier-1 Media)</option>
                <option value="C">Grade C (Single Source / Est.)</option>
                <option value="M">Grade M (Own Model)</option>
              </select>
            </label>
          </div>
          <div className="grid-2">
            <label>
              Source URL
              <input className="input" value={sourceUrl} onChange={(e) => setSourceUrl(e.target.value)} placeholder="https://..." />
            </label>
            <label>
              Source date
              <input className="input" type="date" value={sourceDate} onChange={(e) => setSourceDate(e.target.value)} />
            </label>
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 6 }}>
            <button type="button" className="btn" onClick={onClose}>Cancel</button>
            <button type="submit" className="btn btn-primary" disabled={mutation.isPending}>
              {mutation.isPending ? 'Saving...' : 'Append immutable entry'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
