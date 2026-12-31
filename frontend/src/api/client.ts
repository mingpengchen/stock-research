export type EvidenceGrade = 'A' | 'A-' | 'B' | 'C' | 'M';
export type EpsBasis = 'Gaap' | 'Adjusted';
export type GrowthBasis = 'NextYearConsensus' | 'ThreeToFiveYearCagr' | 'OwnAssumption';
export type HistoricalPeSeriesKind = 'PointInTime1BF' | 'Imported1BF' | 'RealizedForwardProxy' | 'TrailingPeProxy';
export type ThesisStatus = 'Intact' | 'Watch' | 'RedFlag';
export type QuestionStatus = 'Open' | 'Resolved';

export interface WatchlistCompany {
  id: string;
  ticker: string;
  cik: string | null;
  name: string;
  watchlistGroup: string;
  isHolding: boolean;
  valuationEnabled: boolean;
  preferredGrowthBasis: GrowthBasis;
  price: number | null;
  priceAt: string | null;
  ntmPe: number | null;
  forwardPeg: number | null;
  targetBuyPrice: number | null;
  distanceToTargetPct: number | null;
  openQuestionsCount: number;
  thesisStatus: ThesisStatus | null;
}

export interface HistoricalPeStats {
  mean: number | null;
  stdDev: number | null;
  plusOneSd: number | null;
  minusOneSd: number | null;
  min: number | null;
  max: number | null;
  currentPercentile: number | null;
  sampleCount: number;
}

export interface ValuationFormulaTrace {
  price: number | null;
  priceAt: string | null;
  asOfDate: string;
  fy1PeriodEnd: string | null;
  fy1Weight: number | null;
  fy2Weight: number | null;
  fy1Eps: number | null;
  fy1Basis: EpsBasis | null;
  fy2Eps: number | null;
  fy2Basis: EpsBasis | null;
  timeWeightedNtmEps: number | null;
  ntmEpsFormula: string;
  ntmPe: number | null;
  ntmPeFormula: string;
  fy1Pe: number | null;
  fy1PeFormula: string;
  activeGrowthBasis: GrowthBasis;
  activeGrowthPct: number | null;
  forwardPeg: number | null;
  forwardPegFormula: string;
  mixedBasisWarning: string | null;
  ownEps: number | null;
  ownGrowthPct: number | null;
  ownTargetPe: number | null;
  ownTargetPeg: number | null;
  ownImpliedTargetBuyPrice: number | null;
  ownTargetFormula: string | null;
}

export interface ValuationResult {
  price: number | null;
  fy1Weight: number | null;
  fy2Weight: number | null;
  timeWeightedNtmEps: number | null;
  ntmPe: number | null;
  fy1Pe: number | null;
  activeGrowthBasis: GrowthBasis;
  activeGrowthPct: number | null;
  forwardPeg: number | null;
  mixedBasisWarning: string | null;
  ownImpliedTargetBuyPrice: number | null;
  ownScenarioGrade: EvidenceGrade;
  historicalStats: HistoricalPeStats;
  formulaTrace: ValuationFormulaTrace;
  formulaTraceJson: string;
}

export interface ThesisVersion {
  id: string;
  versionNo: number;
  status: ThesisStatus;
  whyWatchOrOwn: string;
  targetBuyValuation: string | null;
  targetPeReference: number | null;
  targetBuyPrice: number | null;
  bullMilestonesJson: string;
  sellRedFlagsJson: string;
  recordedAt: string;
}

export interface KpiObservation {
  id: string;
  periodLabel: string;
  numericValue: number | null;
  textValue: string | null;
  grade: EvidenceGrade;
  sourceQuote: string | null;
  pageRef: string | null;
  recordedAt: string;
}

export interface KpiDefinition {
  id: string;
  kpiKey: string;
  label: string;
  unit: string | null;
  displayOrder: number;
  isSuggested: boolean;
  observations: KpiObservation[];
}

export interface OpenQuestion {
  id: string;
  questionText: string;
  status: QuestionStatus;
  resolutionNote: string | null;
  grade: EvidenceGrade;
  createdAt: string;
  resolvedAt: string | null;
}

export interface EarningsLogEntry {
  id: string;
  periodLabel: string;
  actualYoYQoQ: string;
  consensusOrPriorGuidance: string;
  newGuidance: string;
  assumptionChanged: string;
  sourceUrl: string | null;
  sourceDate: string | null;
  grade: EvidenceGrade;
  recordedAt: string;
}

export interface FilingBrief {
  id: string;
  blobId: string;
  filingType: string;
  periodLabel: string;
  kpiScorecardJson: string;
  qoqChangesJson: string;
  thesisVerdict: string;
  modelName: string;
  createdAt: string;
}

export interface EvidenceEntry {
  id: string;
  panel: string;
  entityType: string;
  entityId: string;
  oldAssumption: string;
  newEvidence: string;
  affectedMetric: string;
  grade: EvidenceGrade;
  sourceUrl: string | null;
  sourceDate: string | null;
  recordedAt: string;
}

export interface CompanyDetail {
  id: string;
  ticker: string;
  cik: string | null;
  name: string;
  watchlistGroup: string;
  isHolding: boolean;
  valuationEnabled: boolean;
  preferredGrowthBasis: GrowthBasis;
  valuation: ValuationResult | null;
  latestThesis: ThesisVersion | null;
  thesisHistory: ThesisVersion[];
  kpis: KpiDefinition[];
  openQuestions: OpenQuestion[];
  earningsLog: EarningsLogEntry[];
  filingBriefs: FilingBrief[];
  evidenceEntries: EvidenceEntry[];
}

export interface HistoricalPePoint {
  asOfDate: string;
  closePrice: number;
  ntmEps: number;
  fy1Weight: number;
  fy2Weight: number;
  forwardPe: number;
  seriesKind: HistoricalPeSeriesKind;
  grade: EvidenceGrade;
  methodologyNote: string;
  sourceProvider: string;
}

export interface HistoricalPeChartResponse {
  companyId: string;
  ticker: string;
  range: string;
  frequency: string;
  activeSeriesKind: HistoricalPeSeriesKind;
  activeGrade: EvidenceGrade;
  methodologyNote: string;
  targetPeReference: number | null;
  stats: HistoricalPeStats;
  points: HistoricalPePoint[];
}

export interface SyncHealth {
  healthy: boolean;
  databaseStatus: string;
  blobStorageStatus: string;
  jobs: {
    id: string;
    jobKey: string;
    description: string;
    cronOrInterval: string;
    isEnabled: boolean;
    lastStartedAt: string | null;
    lastCompletedAt: string | null;
    lastStatus: string | null;
    lastError: string | null;
  }[];
  recentRuns: {
    id: string;
    jobId: string;
    providerName: string;
    status: string;
    recordsUpserted: number;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
  }[];
}

export interface FilingQaAnswer {
  answer: string;
  citations: { pageNo: number | null; sectionHeading: string | null; quote: string }[];
  modelName: string;
  isGrounded: boolean;
}

async function apiFetch<T>(url: string, init?: RequestInit): Promise<T> {
  const res = await fetch(url, init);
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `HTTP ${res.status}`);
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const api = {
  getWatchlist: () => apiFetch<WatchlistCompany[]>('/api/companies'),
  createCompany: (body: {
    ticker: string;
    cik: string | null;
    name: string;
    watchlistGroup: string;
    isHolding: boolean;
    valuationEnabled: boolean;
  }) =>
    apiFetch('/api/companies', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  getCompanyDetail: (id: string) => apiFetch<CompanyDetail>(`/api/companies/${id}`),
  upsertOverrides: (id: string, body: Record<string, unknown>) =>
    apiFetch<ValuationResult>(`/api/companies/${id}/overrides`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  getHistoricalPe: (id: string, params: { range: string; frequency: string; from?: string; to?: string }) => {
    const q = new URLSearchParams({ range: params.range, frequency: params.frequency });
    if (params.from) q.set('from', params.from);
    if (params.to) q.set('to', params.to);
    return apiFetch<HistoricalPeChartResponse>(`/api/companies/${id}/historical-pe?${q.toString()}`);
  },
  updateTargetPe: (id: string, targetPeReference: number | null) =>
    apiFetch(`/api/companies/${id}/thesis/target-pe`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ targetPeReference }),
    }),
  importHistoricalPeCsv: (id: string, file: File) => {
    const fd = new FormData();
    fd.append('file', file);
    return apiFetch<{ imported: number }>(`/api/companies/${id}/historical-pe/import-csv`, {
      method: 'POST',
      body: fd,
    });
  },
  createKpi: (id: string, body: { label: string; unit: string | null; displayOrder: number }) =>
    apiFetch(`/api/companies/${id}/kpis`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  deleteKpi: (companyId: string, kpiId: string) =>
    apiFetch(`/api/companies/${companyId}/kpis/${kpiId}`, { method: 'DELETE' }),
  addKpiObservation: (companyId: string, kpiId: string, body: Record<string, unknown>) =>
    apiFetch(`/api/companies/${companyId}/kpis/${kpiId}/observations`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  createThesisVersion: (companyId: string, body: Record<string, unknown>) =>
    apiFetch(`/api/companies/${companyId}/thesis`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  createQuestion: (companyId: string, body: { questionText: string; grade: EvidenceGrade }) =>
    apiFetch(`/api/companies/${companyId}/questions`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  resolveQuestion: (companyId: string, qId: string, body: { status: QuestionStatus; resolutionNote: string; grade: EvidenceGrade }) =>
    apiFetch(`/api/companies/${companyId}/questions/${qId}`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  createEarningsLog: (companyId: string, body: Record<string, unknown>) =>
    apiFetch(`/api/companies/${companyId}/earnings-log`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  createEvidence: (body: Record<string, unknown>) =>
    apiFetch('/api/evidence', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  syncSecEdgar: (companyId: string) =>
    apiFetch<{ factsInserted: number }>(`/api/companies/${companyId}/sync-edgar`, { method: 'POST' }),
  uploadFiling: (companyId: string, file: File) => {
    const fd = new FormData();
    fd.append('file', file);
    return apiFetch<{ blobId: string; sha256: string; chunkCount: number }>(
      `/api/companies/${companyId}/filings/upload`,
      { method: 'POST', body: fd },
    );
  },
  distillBrief: (companyId: string, blobId: string, filingType: string, periodLabel: string) =>
    apiFetch<FilingBrief>(
      `/api/companies/${companyId}/filings/${blobId}/distill?filingType=${encodeURIComponent(filingType)}&periodLabel=${encodeURIComponent(periodLabel)}`,
      { method: 'POST' },
    ),
  askCompanyQa: (companyId: string, question: string) =>
    apiFetch<FilingQaAnswer>(`/api/companies/${companyId}/qa`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ question }),
    }),
  getSyncHealth: () => apiFetch<SyncHealth>('/api/sync/health'),
  refreshNow: () => apiFetch('/api/sync/refresh-now', { method: 'POST' }),
};
