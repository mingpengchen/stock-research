# Stock Research Workbench — Technical Architecture Specification

**Status:** Finalized architecture specification (read-only planning; no code written yet)  
**Aligned Functional Spec:** `STR-2` (Plan customized stock investment research app — closed `done` / answered with finalized 3-panel functional specification)  
**Repository:** `stock-research` (currently clean at commit `9e3b3c9`)

---

## 1. Confirmed Technical Decisions

| Area | Decision | Notes |
|---|---|---|
| Backend runtime | C# 14 / **.NET 10 LTS** (`ASP.NET Core 10`) | Single-process **Modular Monolith**; supported through Nov 2028 |
| Structured data store | **PostgreSQL 18+** (open-source) | 4 isolated schemas (`shared`, `company_desk`, `ai_stack`, `macro_inflation`), `NUMERIC(18,6)`, SQL `NULL = N/D`, append-only vintages, typed `JSONB` KPIs, `tsvector` + optional `pgvector` |
| Binary & raw artifact store | **Azure Blob Storage** (`filings-original`, `raw-snapshots`) | Original 10-K/10-Q files, slide decks, research PDFs, raw API JSON; local dev uses Azurite emulator |
| Caching | **No Redis initially** (`.NET HybridCache` in-memory) | Postgres + Blob raw snapshots cache external APIs durably; Redis is a 3-line DI swap via `IDistributedCache` if needed later |
| Frontend | **React 19 + TypeScript + Vite SPA** | OpenAPI-generated typed client, TanStack Query & Table, Recharts, responsive desktop + phone layout, English UI with EN/ZH UTF-8 content |
| Hosting & deployment | **Managed Cloud PaaS** (Azure Container Apps + Azure Database for PostgreSQL Flexible Server + Azure Blob Storage) | Cohesive single Azure Resource Group + Managed Identity; portable Dockerfiles keep Railway/Render/VPS viable |
| Single-user access | **Azure Container Apps Built-in Auth** (allowlisted single personal account; optional Cloudflare Access) | Zero multi-tenant auth or RBAC bloat inside C# domain logic |
| Market data & estimates | **Free-first hybrid + manual overrides** | Authoritative free SEC EDGAR XBRL + FRED/BLS/BEA + free equity price/estimate adapter behind `IMarketDataProvider` + Grade `M` own scenarios |
| AI distillation & Q&A | **Provider-agnostic LLM API in C# (`Microsoft.Extensions.AI`)** | Swappable OpenAI / Anthropic / Gemini via secret API key; strict JSON-schema extraction with page/quote citations; per-company grounded filing Q&A |
| Data refresh cadence | **Scheduled background sync + Refresh Now** | In-process `.NET BackgroundService` + PostgreSQL `shared.ingestion_runs` audit log + Sync Health UI; zero separate message brokers |

---

## 2. Solution & Repository Structure

Single monorepo layout:

```text
stock-research/
├── backend/
│   ├── StockResearch.sln
│   ├── src/
│   │   ├── StockResearch.Core/                  # Shared kernel: EvidenceGrade, ValuationEngine, adapter interfaces
│   │   ├── StockResearch.Modules.CompanyDesk/   # Panel 1: watchlist, XBRL facts, valuation, KPIs, briefs, earnings log
│   │   ├── StockResearch.Modules.AiStack/       # Panel 2: AI lab financials, 5Y scenarios, contract-to-cash, verification queue
│   │   ├── StockResearch.Modules.MacroInflation/# Panel 3: CPI/PPI/PCE vintages, staged forecast, 199-item breadth, yields
│   │   └── StockResearch.Api/                   # ASP.NET Core host, OpenAPI export, BackgroundService scheduler, SPA static files
│   └── tests/
│       ├── StockResearch.Core.Tests/            # Deterministic math & evidence-rule unit tests
│       └── StockResearch.Integration.Tests/     # Real PostgreSQL + Azurite container tests
├── frontend/
│   ├── package.json                             # React 19, TypeScript, Vite, TanStack Query/Table, Recharts
│   └── src/
│       ├── api/                                 # Generated OpenAPI TypeScript types & typed client
│       ├── panels/
│       │   ├── company-desk/
│       │   ├── ai-stack/
│       │   └── macro-inflation/
│       └── shared/                              # Evidence grade badges, N/D formatter, Sync Health, Evidence Intake modal
└── infra/
    ├── docker-compose.yml                       # Local dev: PostgreSQL 18 + Azurite + API + Vite
    ├── Dockerfile                               # Multi-stage build (React static bundle + .NET 10 runtime)
    └── azure/                                   # Bicep templates: Container Apps, Postgres Flexible Server, Blob Storage, Key Vault
```

Adding a future Panel 4 requires adding one module project (`StockResearch.Modules.<Name>`), one PostgreSQL schema, and one React panel folder — without modifying existing panel logic.

---

## 3. PostgreSQL Schema Blueprint (4 Isolated Schemas)

Universal rules enforced across every schema:
- **Exact decimals:** `NUMERIC(18,6)` for all prices, EPS, multiples, weights, cash flows, and 4-decimal macro indices. Never `REAL` or `DOUBLE PRECISION`.
- **Missing-value discipline:** SQL `NULL` strictly represents `N/D` (never defaulted to `0`).
- **Evidence grades:** Postgres enum `shared.evidence_grade ('A', 'A-', 'B', 'C', 'M')` on every financial observation, estimate, deal stage, and macro entry.
- **Immutability:** Append-only history tables carry `recorded_at TIMESTAMPTZ NOT NULL DEFAULT now()` and reject in-place updates on historical prints and assumption versions.

### 3.1 `shared` Schema
- `document_blobs` — `id`, `container`, `blob_path`, `sha256` (unique), `file_name`, `content_type`, `byte_size`, `source_url`, `uploaded_at`
- `evidence_entries` — universal immutable `Old assumption → New evidence → Affected metric` log across all 3 panels (`panel`, `entity_type`, `entity_id`, `old_assumption`, `new_evidence`, `affected_metric`, `grade`, `source_url`, `source_date`, `blob_id`, `recorded_at`)
- `ingestion_jobs` & `ingestion_runs` — schedule definitions, last run state, idempotent lock timestamp, provider name, status (`Succeeded/Failed/Partial`), records upserted, raw snapshot `blob_id`, error message

### 3.2 `company_desk` Schema (Phase 1)
- `companies` — `id`, `ticker`, `cik`, `name`, `watchlist_group` (`CoreAiCloudChips`, `OtherFocus`, `AiSupplyChain`, or custom), `is_holding` (explicitly separate from watching), `valuation_enabled` (bool), `created_at`
- `financial_facts` — deterministic SEC EDGAR XBRL facts (`company_id`, `xbrl_tag`, `fiscal_year`, `fiscal_period`, `basis`, `value NUMERIC(18,6)`, `unit`, `accession_no`, `filed_date`, `grade`, `raw_blob_id`, `recorded_at`)
- `price_snapshots` & `daily_price_bars` — intraday/latest price (`company_id`, `price NUMERIC(18,6)`, `price_at`, `provider`, `is_manual`, `raw_blob_id`) plus 10-year daily closing bars (`company_id`, `trade_date`, `close_price NUMERIC(18,6)`, `currency`, `provider`) for historical valuation curves
- `eps_estimates` & `consensus_eps_history` — current FY1/FY2/NTM consensus and Grade `M` overrides (`company_id`, `fiscal_year`, `fiscal_period_end`, `basis` `GAAP|Adjusted`, `eps_value NUMERIC(18,6)`, `growth_3y_5y_cagr`, `analyst_count`, `source_type` `Consensus|Guidance|OwnScenario`, `grade`, `is_override`, `effective_at`, `recorded_at`), plus strictly append-only daily point-in-time snapshots (`company_id`, `as_of_date`, `fy1_period_end`, `fy1_eps`, `fy2_period_end`, `fy2_eps`, `source_kind` `PointInTimeConsensus|RetailEstimateSnapshot|ManualImport`, `grade`, `raw_blob_id`)
- `valuation_snapshots` — computed Glass-Box audit rows (`company_id`, `computed_at`, `price`, `ntm_pe`, `fy1_pe`, `forward_peg`, `active_growth_basis`, `mixed_basis_warning`, `pe_5y_percentile`, `implied_target_buy_price`, `formula_trace JSONB`, `grade`)
- `historical_forward_pe_series` — Bloomberg `1BF`-style daily historical forward P/E time series (`company_id`, `as_of_date`, `close_price NUMERIC(18,6)`, `ntm_eps NUMERIC(18,6)`, `fy1_weight NUMERIC(18,6)`, `fy2_weight NUMERIC(18,6)`, `forward_pe NUMERIC(18,6)`, `series_kind` `PointInTime1BF|Imported1BF|RealizedForwardProxy|TrailingPeProxy`, `grade`, `methodology_note`, `source_provider`, `raw_blob_id`, `recorded_at`) — unique on `(company_id, series_kind, as_of_date)`
- `kpi_definitions` — (`company_id`, `kpi_key`, `label`, `unit`, `display_order`, `is_suggested`, `metadata JSONB`) — adding a new company KPI requires zero DB migrations
- `kpi_observations` — (`kpi_definition_id`, `period_label`, `numeric_value NUMERIC(18,6)`, `text_value`, `extra JSONB`, `grade`, `source_quote`, `page_ref`, `blob_id`, `recorded_at`)
- `thesis_versions` — append-only decision memory (`company_id`, `version_no`, `status` `Intact|Watch|RedFlag`, `why_watch_or_own`, `target_buy_valuation`, `target_pe_reference NUMERIC(18,6)` driving the chart's horizontal threshold line, `target_buy_price`, `bull_milestones JSONB`, `sell_red_flags JSONB`, `recorded_at`)
- `open_questions` — (`company_id`, `question_text`, `status` `Open|Resolved`, `resolution_note`, `grade`, `created_at`, `resolved_at`)
- `earnings_log` — exact 6-column log (`company_id`, `period_label`, `actual_yoy_qoq`, `consensus_or_prior_guidance`, `new_guidance`, `assumption_changed`, `source_url`, `source_date`, `grade`, `recorded_at`)
- `filing_briefs` — (`company_id`, `blob_id`, `filing_type`, `period_label`, `kpi_scorecard JSONB`, `qoq_changes JSONB`, `thesis_verdict`, `model_name`, `created_at`)
- `document_chunks` — (`company_id`, `blob_id`, `chunk_index`, `page_no`, `section_heading`, `content_text`, `search_tsv TSVECTOR`, optional `embedding VECTOR(1536)`)

### 3.3 `ai_stack` Schema (Phase 2)
- `ai_lab_financials` — OpenAI, Anthropic, NeoLabs (`lab_name`, `period_label`, `recognized_revenue`, `arr_run_rate`, `compute_infra_spend`, `operating_profit`, `ocf`, `capex`, `traditional_fcf`, `lease_adjusted_fcf`, `liquidity`, `completed_financing`, `committed_financing` — all nullable `NUMERIC(18,6)`, `grade`, `source_url`, `blob_id`, `recorded_at`)
- `scenario_models` & `scenario_years` — 2027–2031 Bull/Base/Bear baselines + user slider snapshots (`lab_name`, `case_name`, `is_baseline`, `year`, `revenue_r`, `compute_outlay_c`, `other_cost_ratio_p`, `lease_stress_add`); C# pure engine computes FCF breakeven `C / (1 - p)`, coverage `R / (C + O)`, first operating-profit year, first `FCF >= 0` year, and peak cumulative cash burn without mutating baselines
- `contract_deals` & `deal_stage_events` — single canonical deal record preventing double-counting (`deal_code`, `buyer_name`, `supplier_company_id`, `buyer_company_id`, `committed_total`, `stage` `Signed|DeliveredAccepted|RevenueRecognized|CashCollected`, `stage_amount`, `effective_date`, `grade`, `source_url`, `recorded_at`)
- `demand_unit_econ_logs` — non-calculator evidence rows (`layer`, `subject`, `metric_name`, `evidence_tag` `Disclosure|Sample|Benchmark`, `numeric_value`, `text_value`, `grade`, `source_url`, `recorded_at`)
- `verification_queue` — cross-company verification checklist linked to `company_desk.companies` and `ai_stack.contract_deals`

### 3.4 `macro_inflation` Schema (Phase 3)
- `macro_series_vintages` — strictly append-only (`series_code` e.g. `CPI_HEADLINE`, `CPI_CORE`, `PPI_FD_EX_FE`, `PCE_HEADLINE`, `PCE_CORE`, `reference_month`, `vintage_type` `first_release|revision`, `release_date`, `index_level_4dec NUMERIC(18,6)`, `official_1dec_mom`, `pre_release_consensus`, `recomputed_mom`, `ann_3m`, `ann_6m`, `raw_blob_id`, `recorded_at`); DB check rejects mixing PPI ex-trade-services into `PPI_FD_EX_FE`
- `pce_forecasts` — staged snapshots (`reference_month`, `stage` `PreCPI|PostCPI|PostPPI`, `frozen_at`, `forecast_mom`, `implied_index`, `implied_yoy`, `actual_mom`, `mom_error_bps`, `base_revision_error_bps`)
- `pce_breadth_items` & `pce_breadth_monthly` — 199 disaggregated BEA NIPA leaf categories (`is_leaf = true`, excluding parent aggregate rows) computing monthly `% rising`, `% falling`, `% flat`, `% YoY > 3%`, `% 6M ann > 3%`, separating MoM rising from YoY accelerating/decelerating, and recording exact 3% threshold crossers
- `rates_and_spreads` — (`observation_date`, `release_window` `Pre|Post|Daily`, `ust_2y`, `ust_10y_nominal`, `ust_10y_real`, `ai_infra_credit_spread_bps`, `raw_blob_id`, `recorded_at`)

---

## 4. Three-Lane Ingestion, Pure Math Engine & AI Pipeline

1. **Lane 1 — Deterministic Official Feeds (`$0/mo`, no AI):**
   - `SEC EDGAR` (`IFilingProvider`): fetches `submissions/CIK{cik}.json` and `api/xbrl/companyfacts/CIK{cik}.json` with compliant `User-Agent` header and polite rate limiting (≤ 5 req/sec). Archives raw JSON to Azure Blob `raw-snapshots`, parses exact GAAP facts into `company_desk.financial_facts`.
   - `FRED / BLS / BEA` (`IMacroDataProvider`): fetches official CPI, PPI (Final Demand ex-food & energy), PCE, 199-item disaggregated NIPA tables, Treasury yields, and credit spreads. Archives raw payload to `raw-snapshots` before writing append-only vintage rows.
2. **Lane 2 — Prices, Forward Consensus EPS & 5-Year Historical Forward P/E (`IMarketDataProvider`):**
   - Free-first adapter (Alpha Vantage / Yahoo Finance fallback with daily quota guard and Postgres snapshot caching) plus first-class UI manual override and Grade `M` own-scenario input.
   - Pure C# `ValuationEngine` computes NTM time-weighted P/E, FY+1 P/E, Forward PEG (default next-year consensus EPS growth, 1-click toggle to 3–5Y CAGR or own rate), emits automatic mixed-basis warnings (GAAP vs Adjusted mismatch), computes 5-year chart statistics (mean, high/low, ±1 SD bands, current percentile), and returns a complete JSON formula trace.
   - **Bloomberg `1BF`-Style Historical Forward P/E Chart & 3-Tier Data Sourcing Strategy:**
     - **Target UX (matching Bloomberg `BEst P/E Ratio | 1BF`):** Daily Blended Forward 12-month consensus P/E area/line curve (`Daily Close ÷ time-weighted NTM EPS`), range toggles (`1M`, `6M`, `YTD`, `1Y`, `5Y`, `Max`, custom date range, `Daily`/`Weekly`), an editable **horizontal red target/reference line** (e.g., `30x`, synced with `thesis_versions.target_pe_reference`), optional 5Y mean and `±1 SD` reference bands, a **highlighted current multiple callout on the right y-axis** (e.g., `25.34x`) with 5Y percentile, and hover crosshair showing date, price, FY1/FY2 weights, NTM EPS, and active evidence grade.
     - **Free vs. Paid Data Reality:** Daily closing prices for 5–10 years are free (`Yahoo Finance` / `Alpha Vantage` / `Stooq`), and SEC EDGAR XBRL actual EPS is free. However, **true daily point-in-time historical Wall Street consensus EPS** (`what analysts expected on each past trading day`) is **not** available from free APIs; affordable retail APIs (e.g., FMP ~$19–$29/mo, EODHD) retain past-year estimate snapshots rather than guaranteed daily point-in-time revision histories; only institutional/specialized point-in-time feeds (Bloomberg, FactSet Estimates Point-in-Time, S&P Capital IQ, LSEG I/B/E/S, Eulerpool PIT) provide full 5–10Y daily point-in-time `1BF` backfills natively.
     - **3-Tier Honest Architecture:**
       1. *Tier 1 — Daily Auto-Accumulation (`PointInTime1BF`, Grade `A-`/`B`):* From Day 1, daily post-market sync persists every day's `FY1`/`FY2` consensus snapshot (`consensus_eps_history`) + closing price (`daily_price_bars`) and computes daily `1BF` (`historical_forward_pe_series`), building your own authentic point-in-time history automatically at `$0/mo`.
       2. *Tier 2 — Historical Backfill Import / Future Paid Adapter (`Imported1BF`, Grade `A-`/`B`):* Built-in CSV/JSON uploader (for exports from Bloomberg, Koyfin, TIKR, etc.) plus `IMarketDataProvider.GetHistoricalConsensusAsync` so plugging in a paid PIT provider later backfills 5–10Y `1BF` with zero UI changes.
       3. *Tier 3 — Immediate Free 5–10Y Approximation (`RealizedForwardProxy` or `TrailingPeProxy`, Grade `C`):* Out of the box at `$0/mo`, C# combines free 5–10Y daily prices with free SEC EDGAR XBRL actuals to render either hindsight realized next-4-quarter P/E or trailing TTM P/E, always visibly badged with its methodology and Grade `C` so an approximation is never mistaken for point-in-time consensus.
3. **Lane 3 — Unstructured Document Archival, Distillation & Q&A (`IAiProvider` + `IBlobArchive`):**
   - Original 10-K/10-Q HTML/PDFs, earnings slide decks, and research PDFs are hashed (SHA-256) and stored immutably in Azure Blob `filings-original`.
   - C# extracts page-indexed text (`PdfPig` / HTML cleaner), splits into chunks stored in `company_desk.document_chunks` (`tsvector` + optional `pgvector`).
   - `IAiProvider` (using `Microsoft.Extensions.AI`) calls the configured LLM API (OpenAI, Anthropic, or Gemini) with strict structured JSON output to produce the 1-page filing brief (Custom KPI Scorecard with page/quote links, What Changed vs Last Quarter, Thesis & Red-Flag Verdict) and draft KPI observations for captain review.
   - Per-company Q&A retrieves chunks scoped strictly to that `company_id` and requires inline page/quote citations; ungrounded claims are rejected.

---

## 5. Build Piece Decomposition (3 Vertical Outcome Phases)

Splitting into **three vertical phases** (matching `STR-2`'s confirmed rollout order) delivers usable value earliest in Phase 1, provides a captain validation gate before Phases 2 and 3, keeps each PR reviewable, and isolates distinct valuation, AI-scenario, and macro-vintage math risks.

| Piece | Title | Needs | Checkable Picture of Done |
|---|---|---|---|
| `phase-1-company-desk` | Build foundation and Panel 1 (Company Desk) | None (starts on approval) | Unit tests for NTM/FY+1 P/E, Forward PEG basis switching, mixed-basis warnings, 5Y historical P/E mean/±1 SD/percentile & series-kind labeling, `NULL = N/D`, Grade M separation; real Postgres + Azurite integration tests for migrations, immutable logs, SHA-256 blob storage, SEC EDGAR XBRL parsing, idempotent sync; generated OpenAPI TS type-check; desktop & phone responsive + EN/ZH UTF-8 smoke checks |
| `phase-2-ai-stack` | Build Panel 2 (AI Stack End-to-End) | `phase-1-company-desk` (`approved` code) | Unit tests for 2027–2031 scenario equations (`C/(1-p)`, `R/(C+O)`, breakeven & peak burn), baseline immutability, zero deal double-counting; real Postgres integration tests for `ai_stack` migrations and Panel 1 cross-links |
| `phase-3-inflation-macro` | Build Panel 3 (US Inflation and Macro) | `phase-1-company-desk` (`approved` code) | Unit tests for 4-decimal MoM/3M/6M recomputation, MoM-vs-base-revision bps error split, PPI ex-food-&-energy series guard, 199-item leaf-only breadth; real Postgres integration tests proving first-release immutability and FRED/BLS/BEA raw-snapshot archival |

---

## 6. Stated Assumptions, Untouched Items, and Out-of-Scope Boundaries

- **Stated assumptions:**
  - Unified Azure hosting (Azure Container Apps + Azure Database for PostgreSQL Flexible Server + Azure Blob Storage) with Managed Identity and Azure Container Apps Built-in Auth for the single owner; Docker Compose + Azurite provide full zero-cost local parity without needing cloud credentials during development.
  - English UI labels with full UTF-8 English and Chinese support for research notes, KPIs, and briefs.
  - US-listed equities & ADRs use automated SEC EDGAR XBRL; private AI labs and non-US slide decks use PDF/document upload into Azure Blob Storage.
  - No Redis server on day one; `.NET HybridCache` provides the clean DI seam if Redis is added later.
  - `STR-2` (Plan customized stock investment research app) closed as `done` (`answered`) and handed technical architecture and 5-year historical forward P/E sourcing to `STR-3`.
- **Untouched:** Repository `stock-research` (`9e3b3c9`) remains completely untouched by this planning task.
- **Out of scope:** Multi-user/multi-tenant RBAC, high-concurrency horizontal scaling, Kafka/RabbitMQ/Redis clusters, microservices, brokerage sync / trade execution / portfolio P&L, intraday tick charts / technical indicators / options chains, general-purpose cross-screen freeform AI chat, and interactive GPU/token physics calculators in Panel 2.
