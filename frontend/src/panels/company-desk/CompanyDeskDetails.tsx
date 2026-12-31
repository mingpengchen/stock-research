import { useRef, useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, type CompanyDetail, type EvidenceGrade, type FilingQaAnswer, type ThesisStatus } from '../../api/client';
import { EvidenceBadge, ThesisStatusBadge } from '../../shared/Badges';

export function KpisAndQuestionsSection({ company }: { company: CompanyDetail }) {
  const qc = useQueryClient();
  const [newKpiLabel, setNewKpiLabel] = useState('');
  const [newKpiUnit, setNewKpiUnit] = useState('%');
  const [obsKpiId, setObsKpiId] = useState<string | null>(null);
  const [obsPeriod, setObsPeriod] = useState('FY26 Q2');
  const [obsText, setObsText] = useState('');
  const [obsQuote, setObsQuote] = useState('');
  const [obsPage, setObsPage] = useState('');

  const [newQuestion, setNewQuestion] = useState('');
  const [resolvingId, setResolvingId] = useState<string | null>(null);
  const [resolutionNote, setResolutionNote] = useState('');

  const createKpiMut = useMutation({
    mutationFn: () =>
      api.createKpi(company.id, {
        label: newKpiLabel,
        unit: newKpiUnit || null,
        displayOrder: company.kpis.length + 1,
      }),
    onSuccess: () => {
      setNewKpiLabel('');
      qc.invalidateQueries({ queryKey: ['company', company.id] });
    },
  });

  const deleteKpiMut = useMutation({
    mutationFn: (kpiId: string) => api.deleteKpi(company.id, kpiId),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['company', company.id] }),
  });

  const addObsMut = useMutation({
    mutationFn: (kpiId: string) =>
      api.addKpiObservation(company.id, kpiId, {
        periodLabel: obsPeriod,
        numericValue: null,
        textValue: obsText,
        grade: 'A-',
        sourceQuote: obsQuote || null,
        pageRef: obsPage || null,
      }),
    onSuccess: () => {
      setObsKpiId(null);
      setObsText('');
      setObsQuote('');
      setObsPage('');
      qc.invalidateQueries({ queryKey: ['company', company.id] });
    },
  });

  const addQuestionMut = useMutation({
    mutationFn: () => api.createQuestion(company.id, { questionText: newQuestion, grade: 'C' }),
    onSuccess: () => {
      setNewQuestion('');
      qc.invalidateQueries({ queryKey: ['company', company.id] });
      qc.invalidateQueries({ queryKey: ['watchlist'] });
    },
  });

  const resolveQuestionMut = useMutation({
    mutationFn: (qId: string) =>
      api.resolveQuestion(company.id, qId, {
        status: 'Resolved',
        resolutionNote,
        grade: 'A-',
      }),
    onSuccess: () => {
      setResolvingId(null);
      setResolutionNote('');
      qc.invalidateQueries({ queryKey: ['company', company.id] });
      qc.invalidateQueries({ queryKey: ['watchlist'] });
    },
  });

  return (
    <div className="grid-2">
      {/* Suggested + Editable KPI Scorecard */}
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
          <h3 style={{ margin: 0 }}>Company KPIs</h3>
          <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>Zero DB migrations per KPI</span>
        </div>

        <div style={{ display: 'grid', gap: 10, marginBottom: 12 }}>
          {company.kpis.map((k) => {
            const latest = k.observations[0];
            return (
              <div key={k.id} style={{ borderBottom: '1px solid var(--border)', paddingBottom: 8 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
                  <div>
                    <strong>{k.label}</strong>{' '}
                    {k.unit && <span style={{ color: 'var(--text-muted)', fontSize: 12 }}>({k.unit})</span>}
                  </div>
                  <div style={{ display: 'flex', gap: 6 }}>
                    <button className="btn btn-sm" onClick={() => setObsKpiId(obsKpiId === k.id ? null : k.id)}>
                      + Log
                    </button>
                    <button className="btn btn-sm" onClick={() => deleteKpiMut.mutate(k.id)} aria-label={`Delete ${k.label}`}>
                      ×
                    </button>
                  </div>
                </div>
                {latest ? (
                  <div style={{ fontSize: 12, marginTop: 4, display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
                    <span className="mono">{latest.periodLabel}: {latest.numericValue ?? latest.textValue ?? 'N/D'}</span>
                    <EvidenceBadge grade={latest.grade} />
                    {latest.pageRef && <span style={{ color: 'var(--text-muted)' }}>p.{latest.pageRef}</span>}
                  </div>
                ) : (
                  <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 3 }}>N/D — no observation logged yet</div>
                )}
                {obsKpiId === k.id && (
                  <form
                    onSubmit={(e) => {
                      e.preventDefault();
                      addObsMut.mutate(k.id);
                    }}
                    style={{ display: 'grid', gap: 6, marginTop: 8, background: 'var(--surface-muted)', padding: 8, borderRadius: 6 }}
                  >
                    <div className="grid-2">
                      <input className="input" value={obsPeriod} onChange={(e) => setObsPeriod(e.target.value)} placeholder="Period (e.g. FY26 Q2)" required />
                      <input className="input" value={obsText} onChange={(e) => setObsText(e.target.value)} placeholder="Value (e.g. +33% CC)" required />
                    </div>
                    <div className="grid-2">
                      <input className="input" value={obsQuote} onChange={(e) => setObsQuote(e.target.value)} placeholder="Source quote" />
                      <input className="input" value={obsPage} onChange={(e) => setObsPage(e.target.value)} placeholder="Page ref" />
                    </div>
                    <button type="submit" className="btn btn-primary btn-sm">Save observation</button>
                  </form>
                )}
              </div>
            );
          })}
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            createKpiMut.mutate();
          }}
          style={{ display: 'flex', gap: 6 }}
        >
          <input
            className="input"
            value={newKpiLabel}
            onChange={(e) => setNewKpiLabel(e.target.value)}
            placeholder="Add custom KPI (EN/ZH)..."
            required
          />
          <input className="input" style={{ width: 76 }} value={newKpiUnit} onChange={(e) => setNewKpiUnit(e.target.value)} placeholder="Unit" />
          <button type="submit" className="btn btn-primary btn-sm">Add</button>
        </form>
      </div>

      {/* Unresolved Questions (待验证问题) */}
      <div className="card">
        <h3 style={{ margin: '0 0 10px' }}>Open questions (待验证问题)</h3>
        <div style={{ display: 'grid', gap: 8, marginBottom: 12 }}>
          {company.openQuestions.map((q) => (
            <div key={q.id} style={{ borderBottom: '1px solid var(--border)', paddingBottom: 8 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8 }}>
                <div>
                  <div style={{ textDecoration: q.status === 'Resolved' ? 'line-through' : 'none' }}>
                    {q.questionText}
                  </div>
                  {q.resolutionNote && (
                    <div style={{ fontSize: 12, color: 'var(--ok)', marginTop: 2 }}>
                      Resolved: {q.resolutionNote}
                    </div>
                  )}
                </div>
                <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
                  <EvidenceBadge grade={q.grade} />
                  {q.status === 'Open' && (
                    <button className="btn btn-sm" onClick={() => setResolvingId(resolvingId === q.id ? null : q.id)}>
                      Resolve
                    </button>
                  )}
                </div>
              </div>
              {resolvingId === q.id && (
                <form
                  onSubmit={(e) => {
                    e.preventDefault();
                    resolveQuestionMut.mutate(q.id);
                  }}
                  style={{ display: 'flex', gap: 6, marginTop: 6 }}
                >
                  <input
                    className="input"
                    value={resolutionNote}
                    onChange={(e) => setResolutionNote(e.target.value)}
                    placeholder="Evidence that resolved this..."
                    required
                  />
                  <button type="submit" className="btn btn-primary btn-sm">Save</button>
                </form>
              )}
            </div>
          ))}
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            addQuestionMut.mutate();
          }}
          style={{ display: 'flex', gap: 6 }}
        >
          <input
            className="input"
            value={newQuestion}
            onChange={(e) => setNewQuestion(e.target.value)}
            placeholder="Add open question (EN/ZH)..."
            required
          />
          <button type="submit" className="btn btn-primary btn-sm">Add</button>
        </form>
      </div>
    </div>
  );
}

export function ThesisAndEarningsSection({ company }: { company: CompanyDetail }) {
  const qc = useQueryClient();
  const latest = company.latestThesis;
  const [showNewThesis, setShowNewThesis] = useState(false);
  const [status, setStatus] = useState<ThesisStatus>(latest?.status ?? 'Intact');
  const [why, setWhy] = useState(latest?.whyWatchOrOwn ?? '');
  const [targetVal, setTargetVal] = useState(latest?.targetBuyValuation ?? '');
  const [targetPe, setTargetPe] = useState(latest?.targetPeReference?.toString() ?? '30');
  const [targetPrice, setTargetPrice] = useState(latest?.targetBuyPrice?.toString() ?? '');

  const [showAddEarnings, setShowAddEarnings] = useState(false);
  const [periodLabel, setPeriodLabel] = useState('');
  const [actual, setActual] = useState('');
  const [prior, setPrior] = useState('');
  const [newGuid, setNewGuid] = useState('');
  const [changed, setChanged] = useState('');
  const [sourceUrl, setSourceUrl] = useState('');
  const [grade, setGrade] = useState<EvidenceGrade>('A-');

  const thesisMut = useMutation({
    mutationFn: () =>
      api.createThesisVersion(company.id, {
        status,
        whyWatchOrOwn: why,
        targetBuyValuation: targetVal || null,
        targetPeReference: targetPe ? Number(targetPe) : null,
        targetBuyPrice: targetPrice ? Number(targetPrice) : null,
        bullMilestonesJson: latest?.bullMilestonesJson ?? '[]',
        sellRedFlagsJson: latest?.sellRedFlagsJson ?? '[]',
      }),
    onSuccess: () => {
      setShowNewThesis(false);
      qc.invalidateQueries({ queryKey: ['company', company.id] });
      qc.invalidateQueries({ queryKey: ['historical-pe', company.id] });
      qc.invalidateQueries({ queryKey: ['watchlist'] });
    },
  });

  const earningsMut = useMutation({
    mutationFn: () =>
      api.createEarningsLog(company.id, {
        periodLabel,
        actualYoYQoQ: actual,
        consensusOrPriorGuidance: prior,
        newGuidance: newGuid,
        assumptionChanged: changed,
        sourceUrl: sourceUrl || null,
        sourceDate: new Date().toISOString().slice(0, 10),
        grade,
      }),
    onSuccess: () => {
      setShowAddEarnings(false);
      setPeriodLabel('');
      setActual('');
      setPrior('');
      setNewGuid('');
      setChanged('');
      qc.invalidateQueries({ queryKey: ['company', company.id] });
    },
  });

  return (
    <div>
      {/* Decision Memory Thesis Card */}
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <h3 style={{ margin: 0 }}>Decision memory card</h3>
            {latest && <span className="mono" style={{ fontSize: 12, color: 'var(--text-muted)' }}>v{latest.versionNo}</span>}
            <ThesisStatusBadge status={latest?.status} />
          </div>
          <button className="btn btn-sm" onClick={() => setShowNewThesis((v) => !v)}>
            {showNewThesis ? 'Cancel' : 'Append new version'}
          </button>
        </div>

        {latest ? (
          <div style={{ display: 'grid', gap: 8 }}>
            <div><strong>Why watch / own:</strong> {latest.whyWatchOrOwn}</div>
            <div style={{ display: 'flex', gap: 16, flexWrap: 'wrap', fontSize: 13 }}>
              <span><strong>Target valuation:</strong> {latest.targetBuyValuation ?? 'N/D'}</span>
              <span><strong>Chart red line:</strong> <span className="mono">{latest.targetPeReference ? `${latest.targetPeReference}x` : 'N/D'}</span></span>
              <span><strong>Target buy price:</strong> <span className="mono">{latest.targetBuyPrice ? `$${latest.targetBuyPrice}` : 'N/D'}</span></span>
            </div>
          </div>
        ) : (
          <p style={{ color: 'var(--text-muted)', margin: 0 }}>No thesis version recorded yet.</p>
        )}

        {showNewThesis && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              thesisMut.mutate();
            }}
            style={{ display: 'grid', gap: 8, marginTop: 12, paddingTop: 12, borderTop: '1px solid var(--border)' }}
          >
            <div className="grid-4">
              <label>
                Status
                <select className="input" value={status} onChange={(e) => setStatus(e.target.value as ThesisStatus)}>
                  <option value="Intact">Intact</option>
                  <option value="Watch">Watch</option>
                  <option value="RedFlag">Red Flag</option>
                </select>
              </label>
              <label>
                Target valuation
                <input className="input" value={targetVal} onChange={(e) => setTargetVal(e.target.value)} />
              </label>
              <label>
                Chart Target P/E
                <input className="input" type="number" step="0.5" value={targetPe} onChange={(e) => setTargetPe(e.target.value)} />
              </label>
              <label>
                Target buy price ($)
                <input className="input" type="number" step="0.01" value={targetPrice} onChange={(e) => setTargetPrice(e.target.value)} />
              </label>
            </div>
            <label>
              Why watch or own (EN/ZH)
              <textarea className="input" rows={2} value={why} onChange={(e) => setWhy(e.target.value)} required />
            </label>
            <div>
              <button type="submit" className="btn btn-primary btn-sm">Save append-only v{(latest?.versionNo ?? 0) + 1}</button>
            </div>
          </form>
        )}
      </div>

      {/* 6-Column Standardized Earnings Update Log */}
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
          <h3 style={{ margin: 0 }}>Earnings update log (6-column)</h3>
          <button className="btn btn-sm" onClick={() => setShowAddEarnings((v) => !v)}>
            {showAddEarnings ? 'Close' : '+ Log earnings'}
          </button>
        </div>

        {showAddEarnings && (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              earningsMut.mutate();
            }}
            style={{ display: 'grid', gap: 8, marginBottom: 12, padding: 10, background: 'var(--surface-muted)', borderRadius: 6 }}
          >
            <div className="grid-4">
              <input className="input" value={periodLabel} onChange={(e) => setPeriodLabel(e.target.value)} placeholder="Period (e.g. FY26 Q2)" required />
              <input className="input" value={actual} onChange={(e) => setActual(e.target.value)} placeholder="Actual (YoY/QoQ)" required />
              <input className="input" value={prior} onChange={(e) => setPrior(e.target.value)} placeholder="Consensus / Prior guidance" required />
              <input className="input" value={newGuid} onChange={(e) => setNewGuid(e.target.value)} placeholder="New guidance" required />
            </div>
            <div className="grid-4">
              <input className="input" value={changed} onChange={(e) => setChanged(e.target.value)} placeholder="Which assumption changed" required />
              <input className="input" value={sourceUrl} onChange={(e) => setSourceUrl(e.target.value)} placeholder="Source URL" />
              <select className="input" value={grade} onChange={(e) => setGrade(e.target.value as EvidenceGrade)}>
                <option value="A">Grade A</option>
                <option value="A-">Grade A-</option>
                <option value="B">Grade B</option>
                <option value="C">Grade C</option>
              </select>
              <button type="submit" className="btn btn-primary btn-sm">Append row</button>
            </div>
          </form>
        )}

        <div style={{ overflowX: 'auto' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th>Company & Period</th>
                <th>Actual (YoY/QoQ)</th>
                <th>Consensus / Prior</th>
                <th>New Guidance</th>
                <th>Assumption Changed</th>
                <th>Source & Grade</th>
              </tr>
            </thead>
            <tbody>
              {company.earningsLog.length === 0 ? (
                <tr>
                  <td colSpan={6} style={{ color: 'var(--text-muted)' }}>No earnings rows logged yet.</td>
                </tr>
              ) : (
                company.earningsLog.map((e) => (
                  <tr key={e.id}>
                    <td><strong>{company.ticker}</strong> · {e.periodLabel}</td>
                    <td>{e.actualYoYQoQ}</td>
                    <td>{e.consensusOrPriorGuidance}</td>
                    <td>{e.newGuidance}</td>
                    <td>{e.assumptionChanged}</td>
                    <td>
                      <div style={{ display: 'flex', gap: 6, alignItems: 'center', flexWrap: 'wrap' }}>
                        <EvidenceBadge grade={e.grade} />
                        {e.sourceDate && <span className="mono" style={{ fontSize: 11 }}>{e.sourceDate}</span>}
                        {e.sourceUrl && (
                          <a href={e.sourceUrl} target="_blank" rel="noreferrer" style={{ fontSize: 12 }}>
                            Source
                          </a>
                        )}
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}

export function FilingBriefAndQaSection({ company }: { company: CompanyDetail }) {
  const qc = useQueryClient();
  const fileRef = useRef<HTMLInputElement>(null);
  const [lastBlobId, setLastBlobId] = useState<string | null>(company.filingBriefs[0]?.blobId ?? null);
  const [filingType, setFilingType] = useState('10-Q');
  const [periodLabel, setPeriodLabel] = useState('FY26 Q2');
  const [question, setQuestion] = useState('');
  const [qaAnswer, setQaAnswer] = useState<FilingQaAnswer | null>(null);

  const uploadMut = useMutation({
    mutationFn: (file: File) => api.uploadFiling(company.id, file),
    onSuccess: (res) => {
      setLastBlobId(res.blobId);
    },
  });

  const distillMut = useMutation({
    mutationFn: () => api.distillBrief(company.id, lastBlobId!, filingType, periodLabel),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['company', company.id] }),
  });

  const qaMut = useMutation({
    mutationFn: () => api.askCompanyQa(company.id, question),
    onSuccess: (ans) => setQaAnswer(ans),
  });

  return (
    <div className="grid-2">
      <div className="card">
        <h3 style={{ margin: '0 0 10px' }}>1-Page filing brief (Azure Blob + AI)</h3>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: 12 }}>
          <input
            ref={fileRef}
            type="file"
            accept=".pdf,.html,.htm,.txt"
            style={{ display: 'none' }}
            onChange={(e) => {
              const file = e.target.files?.[0];
              if (file) uploadMut.mutate(file);
            }}
          />
          <button className="btn btn-sm" onClick={() => fileRef.current?.click()} disabled={uploadMut.isPending}>
            {uploadMut.isPending ? 'Archiving to Blob...' : 'Upload 10-K / 10-Q / PDF'}
          </button>
          {lastBlobId && (
            <>
              <input className="input" style={{ width: 90 }} value={filingType} onChange={(e) => setFilingType(e.target.value)} />
              <input className="input" style={{ width: 100 }} value={periodLabel} onChange={(e) => setPeriodLabel(e.target.value)} />
              <button className="btn btn-primary btn-sm" onClick={() => distillMut.mutate()} disabled={distillMut.isPending}>
                {distillMut.isPending ? 'Distilling...' : 'Distill 1-page brief'}
              </button>
            </>
          )}
        </div>

        {company.filingBriefs.map((b) => (
          <div key={b.id} style={{ borderTop: '1px solid var(--border)', paddingTop: 10, marginTop: 10 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, color: 'var(--text-muted)' }}>
              <strong>{b.filingType} · {b.periodLabel}</strong>
              <span>{b.modelName}</span>
            </div>
            <p style={{ margin: '6px 0' }}>{b.thesisVerdict}</p>
          </div>
        ))}
      </div>

      <div className="card">
        <h3 style={{ margin: '0 0 10px' }}>Grounded filing Q&A ({company.ticker} only)</h3>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            qaMut.mutate();
          }}
          style={{ display: 'flex', gap: 6, marginBottom: 12 }}
        >
          <input
            className="input"
            value={question}
            onChange={(e) => setQuestion(e.target.value)}
            placeholder={`Ask about ${company.ticker}'s archived filings...`}
            required
          />
          <button type="submit" className="btn btn-primary btn-sm" disabled={qaMut.isPending}>
            {qaMut.isPending ? 'Searching...' : 'Ask'}
          </button>
        </form>

        {qaAnswer && (
          <div style={{ background: 'var(--surface-muted)', padding: 10, borderRadius: 6 }}>
            <div style={{ marginBottom: 8 }}>{qaAnswer.answer}</div>
            {qaAnswer.citations.map((c, idx) => (
              <div key={idx} style={{ fontSize: 12, color: 'var(--text-muted)', borderTop: '1px solid var(--border)', paddingTop: 4, marginTop: 4 }}>
                <strong>Page {c.pageNo ?? '?'}</strong> {c.sectionHeading ? `(${c.sectionHeading})` : ''}: “{c.quote}”
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
