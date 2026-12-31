import { useEffect, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from './api/client';
import { EvidenceBadge, NdValue, ThesisStatusBadge } from './shared/Badges';
import { EvidenceIntakeModal } from './shared/EvidenceIntakeModal';
import { SyncHealthDrawer } from './shared/SyncHealthDrawer';
import { ValuationSection } from './panels/company-desk/ValuationSection';
import {
  FilingBriefAndQaSection,
  KpisAndQuestionsSection,
  ThesisAndEarningsSection,
} from './panels/company-desk/CompanyDeskDetails';

type DeskTab = 'valuation' | 'kpis' | 'thesis' | 'filing' | 'evidence';

const GROUP_LABELS: Record<string, string> = {
  CoreAiCloudChips: 'Core AI / Cloud / Apps / Chips',
  OtherFocus: 'Other Focus',
  AiSupplyChain: 'AI Supply Chain Cross-Checks',
  Custom: 'Custom',
};

export function App() {
  const qc = useQueryClient();
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [activeTab, setActiveTab] = useState<DeskTab>('valuation');
  const [showEvidenceModal, setShowEvidenceModal] = useState(false);
  const [showSyncHealth, setShowSyncHealth] = useState(false);
  const [showAddCompany, setShowAddCompany] = useState(false);

  const [newTicker, setNewTicker] = useState('');
  const [newName, setNewName] = useState('');
  const [newCik, setNewCik] = useState('');
  const [newGroup, setNewGroup] = useState('CoreAiCloudChips');
  const [newIsHolding, setNewIsHolding] = useState(false);

  const { data: watchlist = [], isLoading: watchlistLoading } = useQuery({
    queryKey: ['watchlist'],
    queryFn: api.getWatchlist,
  });

  useEffect(() => {
    if (!selectedId && watchlist.length > 0) {
      const msft = watchlist.find((c) => c.ticker === 'MSFT');
      setSelectedId(msft?.id ?? watchlist[0].id);
    }
  }, [watchlist, selectedId]);

  const { data: companyDetail, isLoading: detailLoading } = useQuery({
    queryKey: ['company', selectedId],
    queryFn: () => api.getCompanyDetail(selectedId!),
    enabled: !!selectedId,
  });

  const refreshMut = useMutation({
    mutationFn: api.refreshNow,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['watchlist'] });
      if (selectedId) qc.invalidateQueries({ queryKey: ['company', selectedId] });
    },
  });

  const edgarMut = useMutation({
    mutationFn: (id: string) => api.syncSecEdgar(id),
    onSuccess: () => {
      if (selectedId) qc.invalidateQueries({ queryKey: ['company', selectedId] });
    },
  });

  const createCompanyMut = useMutation({
    mutationFn: () =>
      api.createCompany({
        ticker: newTicker,
        cik: newCik || null,
        name: newName,
        watchlistGroup: newGroup,
        isHolding: newIsHolding,
        valuationEnabled: true,
      }),
    onSuccess: () => {
      setShowAddCompany(false);
      setNewTicker('');
      setNewName('');
      setNewCik('');
      qc.invalidateQueries({ queryKey: ['watchlist'] });
    },
  });

  const grouped = useMemo(() => {
    const q = search.trim().toLowerCase();
    const filtered = q
      ? watchlist.filter(
          (c) => c.ticker.toLowerCase().includes(q) || c.name.toLowerCase().includes(q),
        )
      : watchlist;

    const map = new Map<string, typeof watchlist>();
    for (const c of filtered) {
      const list = map.get(c.watchlistGroup) ?? [];
      list.push(c);
      map.set(c.watchlistGroup, list);
    }
    return Array.from(map.entries());
  }, [watchlist, search]);

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar-title">
          <span>Stock Research Workbench</span>
          <span className="badge grade-A-">Company Desk</span>
        </div>
        <div className="topbar-actions">
          <button className="btn btn-sm" onClick={() => setShowEvidenceModal(true)}>
            Log evidence
          </button>
          <button className="btn btn-sm" onClick={() => setShowSyncHealth(true)}>
            Sync health
          </button>
          <button
            className="btn btn-primary btn-sm"
            onClick={() => refreshMut.mutate()}
            disabled={refreshMut.isPending}
          >
            {refreshMut.isPending ? 'Refreshing...' : 'Refresh now'}
          </button>
        </div>
      </header>

      <div className="workspace">
        <aside className="sidebar" aria-label="Grouped watchlist">
          <div style={{ display: 'flex', gap: 6, marginBottom: 10 }}>
            <input
              className="input"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Filter ticker or name..."
              aria-label="Filter watchlist"
            />
            <button className="btn btn-sm" onClick={() => setShowAddCompany((v) => !v)}>
              +
            </button>
          </div>

          {showAddCompany && (
            <form
              onSubmit={(e) => {
                e.preventDefault();
                createCompanyMut.mutate();
              }}
              style={{ display: 'grid', gap: 6, marginBottom: 12, padding: 8, background: 'var(--surface-muted)', borderRadius: 6 }}
            >
              <input className="input" value={newTicker} onChange={(e) => setNewTicker(e.target.value)} placeholder="Ticker (e.g. AAPL)" required />
              <input className="input" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Company name" required />
              <input className="input" value={newCik} onChange={(e) => setNewCik(e.target.value)} placeholder="SEC CIK (optional)" />
              <select className="input" value={newGroup} onChange={(e) => setNewGroup(e.target.value)}>
                <option value="CoreAiCloudChips">Core AI / Cloud / Chips</option>
                <option value="OtherFocus">Other Focus</option>
                <option value="AiSupplyChain">AI Supply Chain</option>
                <option value="Custom">Custom</option>
              </select>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 12 }}>
                <input type="checkbox" checked={newIsHolding} onChange={(e) => setNewIsHolding(e.target.checked)} />
                Currently holding (vs watching)
              </label>
              <button type="submit" className="btn btn-primary btn-sm">Add company</button>
            </form>
          )}

          {watchlistLoading ? (
            <p style={{ color: 'var(--text-muted)' }}>Loading watchlist...</p>
          ) : (
            grouped.map(([group, items]) => (
              <div key={group} style={{ marginBottom: 14 }}>
                <div style={{ fontSize: 11, fontWeight: 700, color: 'var(--text-muted)', marginBottom: 6 }}>
                  {GROUP_LABELS[group] ?? group}
                </div>
                <div style={{ display: 'grid', gap: 4 }}>
                  {items.map((c) => {
                    const active = c.id === selectedId;
                    return (
                      <button
                        key={c.id}
                        onClick={() => setSelectedId(c.id)}
                        style={{
                          textAlign: 'left',
                          padding: '8px 10px',
                          borderRadius: 6,
                          border: active ? '1px solid var(--accent)' : '1px solid var(--border)',
                          background: active ? 'var(--surface-muted)' : 'var(--surface)',
                          cursor: 'pointer',
                          display: 'grid',
                          gap: 2,
                        }}
                      >
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                          <span style={{ fontWeight: 700 }}>
                            {c.ticker}{' '}
                            <span style={{ fontWeight: 400, fontSize: 11, color: 'var(--text-muted)' }}>
                              {c.isHolding ? 'Holding' : 'Watching'}
                            </span>
                          </span>
                          <span className="mono" style={{ fontSize: 12 }}>
                            <NdValue value={c.price} prefix="$" />
                          </span>
                        </div>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11, color: 'var(--text-muted)' }}>
                          <span>
                            NTM <NdValue value={c.ntmPe} decimals={1} suffix="x" />
                            {c.openQuestionsCount > 0 ? ` · ${c.openQuestionsCount} Q` : ''}
                          </span>
                          {c.thesisStatus && <ThesisStatusBadge status={c.thesisStatus} />}
                        </div>
                      </button>
                    );
                  })}
                </div>
              </div>
            ))
          )}
        </aside>

        <main className="main-content">
          {detailLoading || !companyDetail ? (
            <p style={{ color: 'var(--text-muted)' }}>Select a company from the watchlist.</p>
          ) : (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: 'wrap', gap: 12, marginBottom: 12 }}>
                <div>
                  <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                    <h1 style={{ margin: 0, fontSize: 22 }}>{companyDetail.ticker}</h1>
                    <span style={{ fontSize: 16, color: 'var(--text-muted)' }}>{companyDetail.name}</span>
                    <span className="badge grade-C">
                      {companyDetail.isHolding ? 'Holding' : 'Watching only'}
                    </span>
                    <ThesisStatusBadge status={companyDetail.latestThesis?.status} />
                  </div>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                  {companyDetail.cik && (
                    <button
                      className="btn btn-sm"
                      onClick={() => edgarMut.mutate(companyDetail.id)}
                      disabled={edgarMut.isPending}
                    >
                      {edgarMut.isPending ? 'Syncing EDGAR...' : 'Sync SEC EDGAR'}
                    </button>
                  )}
                </div>
              </div>

              <div className="tabs" role="tablist">
                <button className={`tab-btn ${activeTab === 'valuation' ? 'active' : ''}`} onClick={() => setActiveTab('valuation')}>
                  Valuation & 1BF
                </button>
                <button className={`tab-btn ${activeTab === 'kpis' ? 'active' : ''}`} onClick={() => setActiveTab('kpis')}>
                  KPIs & Questions ({companyDetail.openQuestions.filter((q) => q.status === 'Open').length})
                </button>
                <button className={`tab-btn ${activeTab === 'thesis' ? 'active' : ''}`} onClick={() => setActiveTab('thesis')}>
                  Thesis & Earnings
                </button>
                <button className={`tab-btn ${activeTab === 'filing' ? 'active' : ''}`} onClick={() => setActiveTab('filing')}>
                  Brief & Q&A
                </button>
                <button className={`tab-btn ${activeTab === 'evidence' ? 'active' : ''}`} onClick={() => setActiveTab('evidence')}>
                  Evidence Log ({companyDetail.evidenceEntries.length})
                </button>
              </div>

              {activeTab === 'valuation' && <ValuationSection company={companyDetail} />}
              {activeTab === 'kpis' && <KpisAndQuestionsSection company={companyDetail} />}
              {activeTab === 'thesis' && <ThesisAndEarningsSection company={companyDetail} />}
              {activeTab === 'filing' && <FilingBriefAndQaSection company={companyDetail} />}
              {activeTab === 'evidence' && (
                <div className="card">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                    <h3 style={{ margin: 0 }}>Immutable evidence log (Old → New)</h3>
                    <button className="btn btn-sm" onClick={() => setShowEvidenceModal(true)}>+ Log evidence</button>
                  </div>
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th>Old assumption</th>
                        <th>New evidence</th>
                        <th>Affected metric</th>
                        <th>Grade & Date</th>
                      </tr>
                    </thead>
                    <tbody>
                      {companyDetail.evidenceEntries.length === 0 ? (
                        <tr>
                          <td colSpan={4} style={{ color: 'var(--text-muted)' }}>No evidence updates logged yet.</td>
                        </tr>
                      ) : (
                        companyDetail.evidenceEntries.map((ev) => (
                          <tr key={ev.id}>
                            <td>{ev.oldAssumption}</td>
                            <td>{ev.newEvidence}</td>
                            <td>{ev.affectedMetric}</td>
                            <td>
                              <EvidenceBadge grade={ev.grade} />{' '}
                              <span className="mono" style={{ fontSize: 11 }}>{ev.sourceDate ?? ''}</span>
                            </td>
                          </tr>
                        ))
                      )}
                    </tbody>
                  </table>
                </div>
              )}
            </>
          )}
        </main>
      </div>

      {showEvidenceModal && (
        <EvidenceIntakeModal
          companies={watchlist}
          defaultCompanyId={selectedId ?? undefined}
          onClose={() => setShowEvidenceModal(false)}
        />
      )}
      {showSyncHealth && <SyncHealthDrawer onClose={() => setShowSyncHealth(false)} />}
    </div>
  );
}
export default App;
