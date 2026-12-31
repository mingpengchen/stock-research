# Stock Research Workbench — Finalized Functional Specification

**Status:** Live editable functional plan carried forward from `STR-2` (planning only; no technical architecture or implementation yet)  
**Target form:** Personal hosted web application accessible on desktop and phone  
**Next step:** Technical architecture and data design continue in `STR-3` (Plan technical architecture for stock research app)

---

## 1. Product Vision & Universal Research Rules

The workbench unifies three interconnected investor panels into one personal system, replacing scattered chat documents with an auditable, repeatable investing loop.

### Shared Rules Across All Three Panels
1. **Five-tier evidence grading (`A / A- / B / C / M`)** displayed on every figure, claim, contract, and scenario:
   - `A` — SEC audited financial statements; completed financing announcements.
   - `A-` — SEC unaudited interim filings; official management or contract disclosures (proves disclosure, not cash collection or delivery).
   - `B` — Tier-1 media reporting non-public figures (Reuters, FT, WSJ).
   - `C` — Single-source estimate or third-party calculation.
   - `M` — Personal scenario or stress-test model (never blended with company guidance or market consensus).
2. **Honest missing values (`N/D`)**: Unverified, unreleased, or unavailable figures remain explicitly blank (`N/D`), never replaced with `0` or guessed proxy values.
3. **Immutable history and audit trail**: First-release data (`首发`), pre-release consensus snapshots, and prior thesis assumptions are never overwritten. Updates append a dated version recording **`Old assumption → New evidence → Affected metric/line`** with source link and grade.
4. **Bilingual content support**: English UI chrome with full native support for Chinese and English company notes, custom KPIs, thesis journals, and distilled briefs.

---

## 2. Rollout Sequence (Confirmed)

| Stage | Scope | Kind | Depends On | Outcome & Checkable Done Criteria |
|---|---|---|---|---|
| **Next Step** | Technical architecture & data design (`STR-3`) | Read-only plan | This functional spec | Verified data-source plan (equity estimates, historical forward P/E series, SEC filings, FRED/BEA macro), storage/hosting/auth design, and AI extraction pipeline ready for phased build. |
| **Phase 1** | **Panel 1: Company Desk** | Build piece 1 | Technical design approved | Grouped watchlist, Glass-Box NTM/FY+1 P/E & Forward PEG with Bloomberg-style historical forward P/E chart (`1BF` daily blended forward 12M consensus P/E, multi-year range toggles, horizontal target/reference line, highlighted right-axis current value) and own-scenario buy target, editable company KPIs, unresolved questions, thesis/red-flag card, 1-page thesis-guided filing brief with citations + filing Q&A, 6-column earnings log, and Evidence Intake flow. |
| **Phase 2** | **Panel 2: AI Stack End-to-End** | Build piece 2 | Phase 1 approved code | OpenAI/Anthropic/NeoLabs historical financials (revenue vs ARR separated, traditional & lease-adjusted FCF), interactive 5-year Bull/Base/Bear sliders, single-record Contract-to-Cash registry (`Signed → Delivered → Revenue → Cash`) linked to Panel 1 company cards, demand/unit-econ evidence log, and Cross-Company Verification Queue. |
| **Phase 3** | **Panel 3: US Inflation & Macro** | Build piece 3 | Phase 1 approved code (independent of Phase 2) | Release calendar, immutable CPI/PPI/PCE Actual-vs-Consensus vintage table with 4-decimal index recomputation, staged CPI+PPI→PCE forecast and post-release MoM-vs-revision error split, 199-item PCE breadth tracker (`>3% YoY`, `6M ann. >3%`, rising vs accelerating, threshold crossers), and 2Y/10Y yield + credit-spread bridge to Panel 1 valuation. |

**Why split into three build pieces:** Each phase delivers an independently useful daily/monthly workflow, gives a real validation gate after living with Company Desk before building Panels 2 and 3, keeps reviews bounded, and isolates distinct domain risks (equity valuation/filing distillation vs multi-year scenario modeling vs macro time-series revisions).

---

## 3. Panel 1: Company Desk (Phase 1)

### 3.1 Grouped Watchlist
- Organizes companies into user-editable groups (default seed groups: *Core AI / Cloud / Apps / Chips* — MSFT, AMZN, GOOGL, META, AMD, NVDA, TSM; *Other Focus* — HOOD, COIN, GE Aerospace strictly separate from GE Vernova; *AI Supply Chain Cross-Checks* — OpenAI & Anthropic, Broadcom, Oracle, Cerebras, Micron, SK hynix, Samsung).
- Explicit distinction: **watching ≠ holding**.
- At-a-glance columns: Ticker, Group, Price & timestamp, NTM P/E, Forward PEG (+ growth basis badge), Distance to Target Buy Price/Valuation, Open Unresolved Questions count, Thesis Status (`Intact` / `Watch` / `Red Flag`).

### 3.2 Glass-Box Valuation Module
- Enabled per company only where earnings multiples are meaningful (can be hidden for pre-profit or distorted firms).
- **Expanded formulas inline** (never a bare ratio):
  - `Next-12-Month (NTM) Forward P/E = Price ÷ Time-Weighted NTM EPS` (blending the remaining months of the current fiscal year and opening months of the next fiscal year, showing exact weights, analyst count `N`, price timestamp, and **GAAP vs Adjusted** label).
  - `Next-Fiscal-Year (FY+1) Forward P/E` displayed alongside NTM.
  - `Forward PEG = Forward P/E ÷ Growth %` with one-click growth-basis selector: **Next-year consensus EPS growth (default)**, **3–5Y CAGR**, or **Own Assumption %**, plus an explicit warning if GAAP and Adjusted inputs would ever mix.
- **Consensus vs Own Scenario Buy Target**: Analyst consensus stays read-only; the user's own EPS, growth rate, and chosen target P/E or PEG live in a side-by-side `Grade M` column that computes the implied **maximum buy price** under the user's own assumptions.
- **Historical Forward P/E Chart (Bloomberg `BEst P/E Ratio | 1BF` aligned)**:
  - **Metric & currency**: Daily **Blended Forward 12-Month (NTM) Consensus P/E** in local currency (`Local CCY`) — directly matching Bloomberg's `BEst P/E Ratio | 1BF` (e.g., `MSFT US Equity`).
  - **Timeframe controls**: Multi-year view supporting custom start/end date pickers (e.g., `10/27/2017` to `10/27/2026`), one-click range toggles (**`1D`, `3D`, `1M`, `6M`, `YTD`, `1Y`, `5Y`, `Max`**, defaulting to `5Y` or the user's saved window), and frequency selector (**`Daily`** default, plus weekly/monthly).
  - **Visual design & interactive reading**: Shaded area-under-line time-series chart with crosshair hover (`Track`), `Zoom` / `Reset`, and a toggleable `Table` data view; **right-side Y-axis** displaying the multiple scale with **today's current forward P/E highlighted in a callout badge on the right y-axis** (e.g., `25.337`) alongside its historical percentile over the active range.
  - **Horizontal target / reference line & overlays**: User-editable horizontal reference/target line(s) across the chart (such as a red horizontal line at `30x` on MSFT) synced to or independently set beside the company's Thesis Card target multiple, plus optional toggleable overlays for historical average, high/low (or ±1 SD) bands, moving averages (`Mov Avgs`), and earnings/filing markers (`Key Events`).
  - **Source & methodology transparency**: Every historical series displays an explicit source/methodology badge and evidence grade distinguishing true point-in-time historical consensus forward EPS (Bloomberg `BEst 1BF` style) from any fallback series (for `STR-3` technical data sourcing to evaluate).

### 3.3 Custom Company Thesis, KPIs & Decision Memory
- **Suggested + Editable KPI Scorecard**: Adding a ticker proposes 4–6 starter business-specific KPIs tailored to that company's actual business mix (e.g., MSFT: Azure YoY reported/constant currency, commercial RPO & short-term conversion, CapEx + finance leases, Copilot paid seats; AMZN: AWS growth/margin, Trainium/Graviton, retail, ads; HOOD: net deposits separate from AUM market appreciation, Gold, trading share, normalized EPS; GE: LEAP new deliveries vs CFM56 aftermarket). Every KPI stays editable so the user can rename, delete, reorder, or add metrics as their thesis evolves instead of starting from a blank page.
- **Unresolved Questions ("待验证问题")**: Company-specific open questions carried forward until earnings or filing evidence resolves them.
- **Decision Memory Card**: Records *Why I watch/own it*, *Target buy valuation/price*, *Bull milestones*, and *Explicit sell/rethink red flags*.

### 3.4 Thesis-Guided Filing Distillation & Filing Q&A
- Supports 10-K, 10-Q, quarterly earnings releases, and uploaded PDF investor presentations.
- Generates one consistent **1-Page Quarterly Brief** for every company:
  1. **Custom KPI Scorecard Update** (this quarter vs prior quarter & YoY, with clickable page/section quote citations).
  2. **What Changed vs Last Quarter** (guidance changes, margin moves, CapEx/lease shifts, new risks).
  3. **Thesis & Red-Flag Status** (direct evidence mapped against the company's unresolved questions and sell triggers).
- **Per-Filing Q&A**: Interactive follow-up questions grounded strictly in that company's ingested filings/decks, returning cited answers.

### 3.5 Standardized Earnings Update Log & Evidence Intake
- **6-column Earnings Log**: `Company & Period | Actual (YoY/QoQ) | Consensus or Prior Guidance | New Guidance | Which Assumption Changed | Source Link, Date & Grade`.
- **"Log Evidence Update" Intake**: Lightweight structured form to convert a filing passage, contract announcement, or insight from an external research chat (such as ChatGPT) into a graded, immutable record (`Old assumption → New evidence → Affected company/KPI/model`).

---

## 4. Panel 2: AI Stack End-to-End (Phase 2)

### 4.1 Model Company Financials (`OpenAI`, `Anthropic`, NeoLabs)
- Structured historical tables strictly separating **Recognized Revenue** from **ARR run-rate** (never merged), tracking compute/infrastructure cost, operating profit/loss, OCF, CapEx, **Traditional FCF**, **Supplemental Lease-Adjusted FCF**, liquidity, and completed vs committed financing — every cell carrying its `A / A- / B / C` evidence grade.

### 4.2 Interactive 5-Year Scenario Lab (Bull / Base / Bear)
- Interactive sliders/inputs for 2027–2031 revenue path `R`, compute/infrastructure cash outlay `C`, other-cost ratio `p`, and lease/uncommitted stress additions.
- Live outputs: **FCF Breakeven Revenue (`C / (1 - p)`)**, **Coverage Ratio (`R / (C + O)`)**, **First Operating Profit Year**, **First FCF ≥ 0 Year**, and **Peak Cumulative Cash Burn**.
- New stress tests save as separate named `Grade M` scenarios without overwriting the baseline.

### 4.3 Contract-to-Cash Master Registry
- One canonical record per major deal/project (counterparty pair, dollar/GW commitment, contract type, delivery/financing/termination conditions, source, grade) progressing across four explicit stages:
  `1. Contract Signed → 2. Capacity Delivered / Accepted → 3. Supplier Revenue Recognized → 4. Cash Collected`.
- Separates buyer procurement commitments, supplier RPO, and supplier quarterly revenue to prevent double-counting, and links directly to the corresponding Panel 1 company cards (`MSFT`, `AMZN`, `GOOGL`, `NVDA`, `AMD`, `AVGO`, `ORCL`, `TSM`).

### 4.4 End-Demand, Inference Economics & Verification Queue
- Evidence-first structured logs (no complex physics calculators) for end-demand monetization channels (ads, consumer subs, enterprise seats, API; Copilot vs OpenAI attribution) and verified inference unit-econ observations (realized price, unit cost, GPU-hours/task, peak utilization — tagged disclosure vs channel sample vs benchmark).
- **Cross-Company Verification Queue**: Active multi-company questions updated via the shared `Old assumption → New evidence` intake flow.

---

## 5. Panel 3: US Inflation & Macro (Phase 3)

### 5.1 Release Calendar & Latest Print Snapshot
- Upcoming CPI, PPI, and PCE release dates and times in local timezone.
- Latest headline and core prints displaying both **official 1-decimal print** and **4-decimal month-over-month inflation recomputed from raw price indexes** (e.g., `+0.2458%` instead of rounded `+0.2%`, avoiding rounding cliffs near `+0.25%`) plus `3M` and `6M annualized` momentum.

### 5.2 Immutable Vintage History Table
- Monthly archive of CPI, PPI (final demand ex-food & energy, never mixed with ex-trade services), and PCE showing `First-Release Actual / Pre-Release Consensus`.
- Subsequent BLS/BEA revisions are stored as dated revision rows/tooltips without overwriting original surprises.

### 5.3 Staged CPI + PPI → PCE Forecast & Error Split
- Locks dated, immutable snapshots of PCE estimates at each milestone (`Pre-CPI` → `Post-CPI` → `Post-PPI`) with implied index and YoY, so later data revisions never overwrite what was predicted beforehand.
- Upon BEA release, decomposes total variance into **monthly forecast error (bps)** vs **prior-month base-index revision**, comparing against both pre-release consensus and the locked post-PPI forecast.

### 5.4 199-Item PCE Inflation Breadth Tracker
- Monthly series across all 199 disaggregated PCE categories (excluding aggregate parent lines): `% Rising YoY`, `% Falling YoY`, `% Flat`, **`% YoY > 3%`**, and **`% 6M Annualized > 3%`**.
- Separates **prices rising MoM** vs **YoY accelerating vs decelerating**, and lists the exact items crossing above or below the 3% threshold each month.

### 5.5 Treasury Yields & Valuation Bridge
- Tracks 2Y Treasury, 10Y Nominal, 10Y Real yields, and AI-infra credit spreads in a consistent pre/post-release window.
- Guided valuation-impact checklist linked to Panel 1: test discount rate/financing cost first for rate-driven moves; update company EPS only on operating/delivery evidence.

---

## 6. Assumptions, Untouched & Out-of-Scope Boundaries

### Stated Assumptions
- Hosted personal web app responsive across desktop and phone.
- Single-user private workspace (no public sharing or multi-user collaboration).
- English UI chrome with full support for Chinese and English research text.
- US-listed equities and ADRs as primary automated filing universe, with manual PDF/note upload for private labs and non-US presentations.

### Out of Scope
- Brokerage integration, trade execution, share counts, tax lots, cost basis, or portfolio P&L tracking.
- General-purpose freeform AI chatbot across all screens (scoped to per-filing Q&A and structured Evidence Intake).
- Intraday tick charts, technical analysis indicators, or options chains.
- Interactive inference token/GPU-hour physics calculators in Panel 2.

### Deferred to Technical Architecture (`STR-3`)
- Market, historical point-in-time forward consensus estimate, and SEC/FRED/BEA API providers, ingestion pipelines, database schema, cloud hosting, authentication, and AI model/provider selection.

### Untouched
- Repository `stock-research` (`9e3b3c9`) remains untouched with no commits, branches, or code changes.
