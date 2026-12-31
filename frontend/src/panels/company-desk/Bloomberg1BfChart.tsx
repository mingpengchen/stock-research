import { useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Area,
  CartesianGrid,
  ComposedChart,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { api, type HistoricalPePoint } from '../../api/client';
import { EvidenceBadge } from '../../shared/Badges';

const RANGES = ['1D', '3D', '1M', '6M', 'YTD', '1Y', '5Y', 'Max'] as const;

export function Bloomberg1BfChart({
  companyId,
  ticker,
}: {
  companyId: string;
  ticker: string;
}) {
  const qc = useQueryClient();
  const fileRef = useRef<HTMLInputElement>(null);
  const [range, setRange] = useState<string>('5Y');
  const [frequency, setFrequency] = useState<'Daily' | 'Weekly'>('Daily');
  const [fromDate, setFromDate] = useState<string>('');
  const [toDate, setToDate] = useState<string>('');
  const [showBands, setShowBands] = useState<boolean>(true);
  const [showTable, setShowTable] = useState<boolean>(false);
  const [targetInput, setTargetInput] = useState<string>('');

  const { data, isLoading } = useQuery({
    queryKey: ['historical-pe', companyId, range, frequency, fromDate, toDate],
    queryFn: () =>
      api.getHistoricalPe(companyId, {
        range,
        frequency,
        from: fromDate || undefined,
        to: toDate || undefined,
      }),
  });

  const targetMutation = useMutation({
    mutationFn: (val: number | null) => api.updateTargetPe(companyId, val),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['historical-pe', companyId] });
      qc.invalidateQueries({ queryKey: ['company', companyId] });
    },
  });

  const csvMutation = useMutation({
    mutationFn: (file: File) => api.importHistoricalPeCsv(companyId, file),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['historical-pe', companyId] });
    },
  });

  const points = data?.points ?? [];
  const latestPoint = points.length > 0 ? points[points.length - 1] : null;
  const activeTarget = data?.targetPeReference ?? null;

  const yValues = points.map((p) => p.forwardPe);
  if (activeTarget !== null) yValues.push(activeTarget);
  if (showBands && data?.stats.plusOneSd) yValues.push(data.stats.plusOneSd);
  if (showBands && data?.stats.minusOneSd) yValues.push(data.stats.minusOneSd);

  const minY = yValues.length > 0 ? Math.floor(Math.min(...yValues) * 0.9) : 10;
  const maxY = yValues.length > 0 ? Math.ceil(Math.max(...yValues) * 1.08) : 40;

  return (
    <div className="bloomberg-panel" style={{ marginBottom: 16 }}>
      {/* Top toolbar matching Bloomberg BEst P/E Ratio | 1BF */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8, marginBottom: 8 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
          <span style={{ background: '#d97706', color: '#000', fontWeight: 700, padding: '2px 8px', borderRadius: 3, fontSize: 12 }}>
            {ticker} US Equity
          </span>
          <span style={{ background: '#1e293b', color: '#f8fafc', padding: '2px 8px', borderRadius: 3, fontSize: 12, fontWeight: 600 }}>
            BEst P/E Ratio | 1BF
          </span>
          <span style={{ fontSize: 12, color: '#94a3b8' }}>Local CCY</span>
          {data && <EvidenceBadge grade={data.activeGrade} />}
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
          <label style={{ fontSize: 11, color: '#94a3b8', display: 'flex', alignItems: 'center', gap: 4 }}>
            Target P/E
            <input
              type="number"
              step="0.5"
              value={targetInput || (activeTarget ?? '')}
              onChange={(e) => setTargetInput(e.target.value)}
              placeholder="30"
              style={{
                width: 64,
                background: '#0f172a',
                color: '#f8fafc',
                border: '1px solid #ef4444',
                borderRadius: 4,
                padding: '2px 6px',
                fontSize: 12,
              }}
            />
          </label>
          <button
            className="bloomberg-btn"
            onClick={() => {
              const parsed = parseFloat(targetInput);
              targetMutation.mutate(Number.isFinite(parsed) ? parsed : null);
              setTargetInput('');
            }}
          >
            Set red line
          </button>
          <input
            ref={fileRef}
            type="file"
            accept=".csv,text/csv"
            style={{ display: 'none' }}
            onChange={(e) => {
              const file = e.target.files?.[0];
              if (file) csvMutation.mutate(file);
            }}
          />
          <button className="bloomberg-btn" onClick={() => fileRef.current?.click()} disabled={csvMutation.isPending}>
            {csvMutation.isPending ? 'Importing...' : 'Import 1BF CSV'}
          </button>
        </div>
      </div>

      {/* Range & frequency controls */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8, marginBottom: 10 }}>
        <div style={{ display: 'flex', gap: 4, flexWrap: 'wrap' }}>
          {RANGES.map((r) => (
            <button
              key={r}
              className={`bloomberg-btn ${range === r && !fromDate ? 'active' : ''}`}
              onClick={() => {
                setFromDate('');
                setToDate('');
                setRange(r);
              }}
            >
              {r}
            </button>
          ))}
          <button
            className={`bloomberg-btn ${frequency === 'Daily' ? 'active' : ''}`}
            onClick={() => setFrequency('Daily')}
          >
            Daily
          </button>
          <button
            className={`bloomberg-btn ${frequency === 'Weekly' ? 'active' : ''}`}
            onClick={() => setFrequency('Weekly')}
          >
            Weekly
          </button>
          <button
            className={`bloomberg-btn ${showBands ? 'active' : ''}`}
            onClick={() => setShowBands((v) => !v)}
          >
            Mean / ±1 SD
          </button>
          <button
            className={`bloomberg-btn ${showTable ? 'active' : ''}`}
            onClick={() => setShowTable((v) => !v)}
          >
            Table
          </button>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
          <input
            type="date"
            value={fromDate}
            onChange={(e) => setFromDate(e.target.value)}
            aria-label="Start date"
            style={{ background: '#0f172a', color: '#e2e8f0', border: '1px solid #26354d', borderRadius: 4, padding: '2px 6px', fontSize: 11 }}
          />
          <span style={{ color: '#64748b' }}>-</span>
          <input
            type="date"
            value={toDate}
            onChange={(e) => setToDate(e.target.value)}
            aria-label="End date"
            style={{ background: '#0f172a', color: '#e2e8f0', border: '1px solid #26354d', borderRadius: 4, padding: '2px 6px', fontSize: 11 }}
          />
          {(fromDate || toDate) && (
            <button className="bloomberg-btn" onClick={() => { setFromDate(''); setToDate(''); }}>
              Reset
            </button>
          )}
        </div>
      </div>

      {/* Main Chart or Table */}
      {isLoading ? (
        <div style={{ height: 320, display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#94a3b8' }}>
          Loading 1BF historical forward P/E...
        </div>
      ) : points.length === 0 ? (
        <div style={{ height: 220, display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#94a3b8', textAlign: 'center', padding: 16 }}>
          No historical 1BF points yet for {ticker}. Daily post-market sync accumulates PointInTime1BF automatically, or upload a CSV export above.
        </div>
      ) : showTable ? (
        <div style={{ maxHeight: 340, overflowY: 'auto', background: '#0b1424', borderRadius: 6 }}>
          <table className="data-table" style={{ color: '#e2e8f0' }}>
            <thead>
              <tr>
                <th>Date</th>
                <th>Close</th>
                <th>NTM EPS</th>
                <th>FY1/FY2 Wt</th>
                <th>1BF P/E</th>
                <th>Series</th>
              </tr>
            </thead>
            <tbody>
              {[...points].reverse().slice(0, 150).map((p) => (
                <tr key={p.asOfDate}>
                  <td className="mono">{p.asOfDate}</td>
                  <td className="mono">${p.closePrice.toFixed(2)}</td>
                  <td className="mono">${p.ntmEps.toFixed(2)}</td>
                  <td className="mono">{(p.fy1Weight * 100).toFixed(0)}% / {(p.fy2Weight * 100).toFixed(0)}%</td>
                  <td className="mono" style={{ fontWeight: 600 }}>{p.forwardPe.toFixed(3)}x</td>
                  <td>{p.seriesKind} ({p.grade})</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <div style={{ position: 'relative', height: 340 }}>
          <ResponsiveContainer width="100%" height="100%">
            <ComposedChart data={points} margin={{ top: 12, right: 64, left: 6, bottom: 8 }}>
              <defs>
                <linearGradient id="bloomberg1bfFill" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="5%" stopColor="#1e40af" stopOpacity={0.55} />
                  <stop offset="95%" stopColor="#060d18" stopOpacity={0.1} />
                </linearGradient>
              </defs>
              <CartesianGrid stroke="#1e293b" strokeDasharray="2 3" />
              <XAxis
                dataKey="asOfDate"
                stroke="#64748b"
                tick={{ fill: '#94a3b8', fontSize: 11 }}
                minTickGap={42}
              />
              <YAxis
                orientation="right"
                domain={[minY, maxY]}
                stroke="#64748b"
                tick={{ fill: '#cbd5e1', fontSize: 11 }}
                tickFormatter={(v: number) => v.toFixed(0)}
              />
              <Tooltip
                content={({ active, payload }) => {
                  if (!active || !payload?.length) return null;
                  const p = payload[0].payload as HistoricalPePoint;
                  return (
                    <div style={{ background: '#0f172a', border: '1px solid #334155', padding: '8px 10px', borderRadius: 6, fontSize: 12, color: '#f8fafc' }}>
                      <div className="mono" style={{ fontWeight: 700, marginBottom: 4 }}>{p.asOfDate}</div>
                      <div>1BF P/E: <strong className="mono">{p.forwardPe.toFixed(3)}x</strong></div>
                      <div>Close: <span className="mono">${p.closePrice.toFixed(2)}</span></div>
                      <div>NTM EPS: <span className="mono">${p.ntmEps.toFixed(2)}</span> ({(p.fy1Weight * 100).toFixed(0)}%/{(p.fy2Weight * 100).toFixed(0)}%)</div>
                      <div style={{ color: '#94a3b8', marginTop: 2 }}>{p.seriesKind} · Grade {p.grade}</div>
                    </div>
                  );
                }}
              />
              {showBands && data?.stats.mean && (
                <ReferenceLine
                  y={data.stats.mean}
                  stroke="#94a3b8"
                  strokeDasharray="4 4"
                  label={{ value: `Mean ${data.stats.mean.toFixed(1)}x`, position: 'insideTopLeft', fill: '#94a3b8', fontSize: 11 }}
                />
              )}
              {showBands && data?.stats.plusOneSd && (
                <ReferenceLine y={data.stats.plusOneSd} stroke="#475569" strokeDasharray="2 4" />
              )}
              {showBands && data?.stats.minusOneSd && (
                <ReferenceLine y={data.stats.minusOneSd} stroke="#475569" strokeDasharray="2 4" />
              )}
              {activeTarget !== null && (
                <ReferenceLine
                  y={activeTarget}
                  stroke="#ef4444"
                  strokeWidth={2}
                  label={{ value: `Target ${activeTarget.toFixed(1)}x`, position: 'insideTopRight', fill: '#fca5a5', fontSize: 11 }}
                />
              )}
              <Area
                type="monotone"
                dataKey="forwardPe"
                stroke="#ffffff"
                strokeWidth={1.6}
                fill="url(#bloomberg1bfFill)"
                isAnimationActive={false}
              />
            </ComposedChart>
          </ResponsiveContainer>

          {/* Right-axis current multiple callout badge matching Bloomberg screenshot */}
          {latestPoint && (
            <div
              style={{
                position: 'absolute',
                right: 4,
                top: 14,
                background: '#ffffff',
                color: '#000000',
                fontWeight: 700,
                fontSize: 12,
                padding: '3px 7px',
                borderRadius: 3,
                boxShadow: '0 2px 6px rgba(0,0,0,0.4)',
              }}
              className="mono"
              title="Current 1BF Forward P/E"
            >
              {latestPoint.forwardPe.toFixed(3)}
            </div>
          )}
        </div>
      )}

      {/* Footer stats + honest methodology disclosure */}
      {data && (
        <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 10, marginTop: 10, fontSize: 12, color: '#94a3b8' }}>
          <div style={{ display: 'flex', gap: 14, flexWrap: 'wrap' }}>
            <span>Mean: <strong className="mono" style={{ color: '#e2e8f0' }}>{data.stats.mean?.toFixed(2) ?? 'N/D'}x</strong></span>
            <span>±1 SD: <strong className="mono" style={{ color: '#e2e8f0' }}>{data.stats.minusOneSd?.toFixed(1) ?? 'N/D'}–{data.stats.plusOneSd?.toFixed(1) ?? 'N/D'}x</strong></span>
            <span>5Y %ile: <strong className="mono" style={{ color: '#e2e8f0' }}>{data.stats.currentPercentile?.toFixed(1) ?? 'N/D'}%</strong></span>
          </div>
          <div>
            <span>{data.activeSeriesKind} · {data.methodologyNote}</span>
          </div>
        </div>
      )}
    </div>
  );
}
