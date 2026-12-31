import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, type CompanyDetail, type EpsBasis, type GrowthBasis } from '../../api/client';
import { EvidenceBadge, NdValue } from '../../shared/Badges';
import { Bloomberg1BfChart } from './Bloomberg1BfChart';

export function ValuationSection({ company }: { company: CompanyDetail }) {
  const qc = useQueryClient();
  const [showOverrides, setShowOverrides] = useState(false);

  const val = company.valuation;
  const trace = val?.formulaTrace;

  const [manualPrice, setManualPrice] = useState(val?.price?.toString() ?? '');
  const [fy1Eps, setFy1Eps] = useState(trace?.fy1Eps?.toString() ?? '');
  const [fy1End, setFy1End] = useState(trace?.fy1PeriodEnd ?? '2027-06-30');
  const [fy1Basis, setFy1Basis] = useState<EpsBasis>(trace?.fy1Basis ?? 'Adjusted');
  const [fy2Eps, setFy2Eps] = useState(trace?.fy2Eps?.toString() ?? '');
  const [fy2End, setFy2End] = useState('2028-06-30');
  const [fy2Basis, setFy2Basis] = useState<EpsBasis>(trace?.fy2Basis ?? 'Adjusted');
  const [ownEps, setOwnEps] = useState(trace?.ownEps?.toString() ?? '');
  const [ownGrowthPct, setOwnGrowthPct] = useState(trace?.ownGrowthPct?.toString() ?? '');
  const [ownTargetPe, setOwnTargetPe] = useState(trace?.ownTargetPe?.toString() ?? '');
  const [ownTargetPeg, setOwnTargetPeg] = useState(trace?.ownTargetPeg?.toString() ?? '');

  const overrideMutation = useMutation({
    mutationFn: (payload: Record<string, unknown>) => api.upsertOverrides(company.id, payload),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['company', company.id] });
      qc.invalidateQueries({ queryKey: ['watchlist'] });
      setShowOverrides(false);
    },
  });

  if (!company.valuationEnabled) {
    return (
      <div className="card">
        <strong>Earnings multiples hidden</strong>
        <p style={{ margin: '4px 0 0', color: 'var(--text-muted)' }}>
          Valuation multiples are disabled for {company.ticker} (pre-profit or private AI lab). Track financials and evidence in KPIs and Evidence Log.
        </p>
      </div>
    );
  }

  return (
    <div>
      {/* Mixed-basis warning */}
      {val?.mixedBasisWarning && (
        <div
          className="card"
          style={{ borderColor: '#f59e0b', background: '#fffbeb', color: '#92400e', marginBottom: 14 }}
        >
          <strong>Mixed-basis warning:</strong> {val.mixedBasisWarning}
        </div>
      )}

      {/* Glass-Box Valuation Cards (inline formulas, never bare ratios) */}
      <div className="grid-4" style={{ marginBottom: 14 }}>
        <div className="card" style={{ marginBottom: 0 }}>
          <div style={{ fontSize: 12, color: 'var(--text-muted)', display: 'flex', justifyContent: 'space-between' }}>
            <span>NTM Forward P/E</span>
            <EvidenceBadge grade="B" />
          </div>
          <div style={{ fontSize: 22, fontWeight: 700, margin: '4px 0' }}>
            <NdValue value={val?.ntmPe} decimals={2} suffix="x" />
          </div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }} className="mono">
            {trace?.ntmPeFormula ?? 'N/D'}
          </div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 2 }} className="mono">
            NTM EPS: {trace?.ntmEpsFormula ?? 'N/D'}
          </div>
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>FY+1 Forward P/E</div>
          <div style={{ fontSize: 22, fontWeight: 700, margin: '4px 0' }}>
            <NdValue value={val?.fy1Pe} decimals={2} suffix="x" />
          </div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }} className="mono">
            {trace?.fy1PeFormula ?? 'N/D'}
          </div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 2 }}>
            Basis: {trace?.fy1Basis ?? 'N/D'}
          </div>
        </div>

        <div className="card" style={{ marginBottom: 0 }}>
          <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>Forward PEG</div>
          <div style={{ fontSize: 22, fontWeight: 700, margin: '4px 0' }}>
            <NdValue value={val?.forwardPeg} decimals={2} />
          </div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }} className="mono">
            {trace?.forwardPegFormula ?? 'N/D'}
          </div>
          <div style={{ display: 'flex', gap: 4, marginTop: 6, flexWrap: 'wrap' }}>
            {(['NextYearConsensus', 'ThreeToFiveYearCagr', 'OwnAssumption'] as GrowthBasis[]).map((gb) => (
              <button
                key={gb}
                className={`btn btn-sm ${val?.activeGrowthBasis === gb ? 'btn-primary' : ''}`}
                onClick={() => overrideMutation.mutate({ selectedGrowthBasis: gb })}
                style={{ fontSize: 11, padding: '2px 6px' }}
              >
                {gb === 'NextYearConsensus' ? 'Next-Yr' : gb === 'ThreeToFiveYearCagr' ? '3-5Y CAGR' : 'Own'}
              </button>
            ))}
          </div>
        </div>

        <div className="card" style={{ marginBottom: 0, borderColor: '#d8b4fe', background: '#faf5ff' }}>
          <div style={{ fontSize: 12, color: '#6b21a8', display: 'flex', justifyContent: 'space-between' }}>
            <span>Own Scenario Buy Target</span>
            <EvidenceBadge grade="M" />
          </div>
          <div style={{ fontSize: 22, fontWeight: 700, margin: '4px 0', color: '#581c87' }}>
            <NdValue value={val?.ownImpliedTargetBuyPrice} decimals={2} prefix="$" />
          </div>
          <div style={{ fontSize: 11, color: '#6b21a8' }} className="mono">
            {trace?.ownTargetFormula ?? 'Set Grade M target P/E or PEG'}
          </div>
        </div>
      </div>

      {/* Folded manual overrides & Grade M editor */}
      <div style={{ marginBottom: 14 }}>
        <button className="btn btn-sm" onClick={() => setShowOverrides((v) => !v)}>
          {showOverrides ? 'Hide overrides & Grade M inputs' : 'Edit price / consensus overrides & Grade M scenario'}
        </button>
        {showOverrides && (
          <form
            className="card"
            style={{ marginTop: 10 }}
            onSubmit={(e) => {
              e.preventDefault();
              const num = (s: string) => (s.trim() === '' ? null : Number(s));
              overrideMutation.mutate({
                manualPrice: num(manualPrice),
                fy1PeriodEnd: fy1End || null,
                fy1Eps: num(fy1Eps),
                fy1Basis,
                fy2PeriodEnd: fy2End || null,
                fy2Eps: num(fy2Eps),
                fy2Basis,
                ownEps: num(ownEps),
                ownGrowthPct: num(ownGrowthPct),
                ownTargetPe: num(ownTargetPe),
                ownTargetPeg: num(ownTargetPeg),
              });
            }}
          >
            <div className="grid-4" style={{ marginBottom: 10 }}>
              <label>
                Manual price ($)
                <input className="input" type="number" step="0.01" value={manualPrice} onChange={(e) => setManualPrice(e.target.value)} />
              </label>
              <label>
                FY1 EPS ($)
                <input className="input" type="number" step="0.01" value={fy1Eps} onChange={(e) => setFy1Eps(e.target.value)} />
              </label>
              <label>
                FY1 Period End
                <input className="input" type="date" value={fy1End} onChange={(e) => setFy1End(e.target.value)} />
              </label>
              <label>
                FY1 Basis
                <select className="input" value={fy1Basis} onChange={(e) => setFy1Basis(e.target.value as EpsBasis)}>
                  <option value="Adjusted">Adjusted</option>
                  <option value="Gaap">GAAP</option>
                </select>
              </label>
            </div>
            <div className="grid-4" style={{ marginBottom: 10 }}>
              <label>
                FY2 EPS ($)
                <input className="input" type="number" step="0.01" value={fy2Eps} onChange={(e) => setFy2Eps(e.target.value)} />
              </label>
              <label>
                FY2 Period End
                <input className="input" type="date" value={fy2End} onChange={(e) => setFy2End(e.target.value)} />
              </label>
              <label>
                FY2 Basis
                <select className="input" value={fy2Basis} onChange={(e) => setFy2Basis(e.target.value as EpsBasis)}>
                  <option value="Adjusted">Adjusted</option>
                  <option value="Gaap">GAAP</option>
                </select>
              </label>
              <label>
                Grade M Own EPS ($)
                <input className="input" type="number" step="0.01" value={ownEps} onChange={(e) => setOwnEps(e.target.value)} />
              </label>
            </div>
            <div className="grid-4">
              <label>
                Grade M Growth (%)
                <input className="input" type="number" step="0.1" value={ownGrowthPct} onChange={(e) => setOwnGrowthPct(e.target.value)} />
              </label>
              <label>
                Grade M Target P/E
                <input className="input" type="number" step="0.5" value={ownTargetPe} onChange={(e) => setOwnTargetPe(e.target.value)} />
              </label>
              <label>
                Grade M Target PEG
                <input className="input" type="number" step="0.1" value={ownTargetPeg} onChange={(e) => setOwnTargetPeg(e.target.value)} />
              </label>
              <div style={{ display: 'flex', alignItems: 'flex-end' }}>
                <button type="submit" className="btn btn-primary" disabled={overrideMutation.isPending}>
                  {overrideMutation.isPending ? 'Saving...' : 'Apply overrides'}
                </button>
              </div>
            </div>
          </form>
        )}
      </div>

      {/* Bloomberg 1BF Historical Forward P/E Chart */}
      <Bloomberg1BfChart companyId={company.id} ticker={company.ticker} />
    </div>
  );
}
