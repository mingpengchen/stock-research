using Microsoft.EntityFrameworkCore;
using StockResearch.Core.Domain;
using StockResearch.Core.Valuation;
using StockResearch.Modules.CompanyDesk.Data;
using StockResearch.Modules.CompanyDesk.Entities;

namespace StockResearch.Modules.CompanyDesk.Services;

public static class SeedDataService
{
    public static async Task EnsureSeededAsync(StockResearchDbContext db, CancellationToken ct = default)
    {
        if (await db.Companies.AnyAsync(ct))
        {
            return;
        }

        var companies = new List<Company>
        {
            // Core AI / Cloud / Apps / Chips
            new() { Ticker = "MSFT", Cik = "0000789019", Name = "Microsoft Corporation", WatchlistGroup = "CoreAiCloudChips", IsHolding = true, ValuationEnabled = true },
            new() { Ticker = "AMZN", Cik = "0001018724", Name = "Amazon.com, Inc.", WatchlistGroup = "CoreAiCloudChips", IsHolding = true, ValuationEnabled = true },
            new() { Ticker = "GOOGL", Cik = "0001652044", Name = "Alphabet Inc.", WatchlistGroup = "CoreAiCloudChips", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "META", Cik = "0001326801", Name = "Meta Platforms, Inc.", WatchlistGroup = "CoreAiCloudChips", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "AMD", Cik = "0000002488", Name = "Advanced Micro Devices, Inc.", WatchlistGroup = "CoreAiCloudChips", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "NVDA", Cik = "0001045810", Name = "NVIDIA Corporation", WatchlistGroup = "CoreAiCloudChips", IsHolding = true, ValuationEnabled = true },
            new() { Ticker = "TSM", Cik = "0001046179", Name = "Taiwan Semiconductor Manufacturing", WatchlistGroup = "CoreAiCloudChips", IsHolding = false, ValuationEnabled = true },

            // Other Focus (GE Aerospace strictly separate from GE Vernova)
            new() { Ticker = "HOOD", Cik = "0001783879", Name = "Robinhood Markets, Inc.", WatchlistGroup = "OtherFocus", IsHolding = true, ValuationEnabled = true },
            new() { Ticker = "COIN", Cik = "0001679788", Name = "Coinbase Global, Inc.", WatchlistGroup = "OtherFocus", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "GE", Cik = "0000040545", Name = "GE Aerospace", WatchlistGroup = "OtherFocus", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "GEV", Cik = "0001996810", Name = "GE Vernova Inc.", WatchlistGroup = "OtherFocus", IsHolding = false, ValuationEnabled = true },

            // AI Supply Chain Cross-Checks
            new() { Ticker = "OPENAI", Cik = null, Name = "OpenAI (Private Lab)", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = false },
            new() { Ticker = "ANTHROPIC", Cik = null, Name = "Anthropic (Private Lab)", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = false },
            new() { Ticker = "AVGO", Cik = "0001730168", Name = "Broadcom Inc.", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "ORCL", Cik = "0001341439", Name = "Oracle Corporation", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "CEREBRAS", Cik = null, Name = "Cerebras Systems", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = false },
            new() { Ticker = "MU", Cik = "0000723125", Name = "Micron Technology, Inc.", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "000660.KS", Cik = null, Name = "SK hynix Inc.", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = true },
            new() { Ticker = "005930.KS", Cik = null, Name = "Samsung Electronics Co., Ltd.", WatchlistGroup = "AiSupplyChain", IsHolding = false, ValuationEnabled = true }
        };

        db.Companies.AddRange(companies);
        await db.SaveChangesAsync(ct);

        var msft = companies.First(c => c.Ticker == "MSFT");
        var amzn = companies.First(c => c.Ticker == "AMZN");
        var hood = companies.First(c => c.Ticker == "HOOD");
        var ge = companies.First(c => c.Ticker == "GE");
        var nvda = companies.First(c => c.Ticker == "NVDA");

        // Suggested KPIs (zero DB migrations per KPI)
        db.KpiDefinitions.AddRange(
            new KpiDefinition { CompanyId = msft.Id, KpiKey = "azure_yoy_cc", Label = "Azure YoY (Reported / CC)", Unit = "%", DisplayOrder = 1, IsSuggested = true },
            new KpiDefinition { CompanyId = msft.Id, KpiKey = "commercial_rpo", Label = "Commercial RPO & ST Conversion", Unit = "$B", DisplayOrder = 2, IsSuggested = true },
            new KpiDefinition { CompanyId = msft.Id, KpiKey = "capex_plus_leases", Label = "CapEx + Finance Leases", Unit = "$B", DisplayOrder = 3, IsSuggested = true },
            new KpiDefinition { CompanyId = msft.Id, KpiKey = "copilot_paid_seats", Label = "Copilot Paid Seats", Unit = "M", DisplayOrder = 4, IsSuggested = true },

            new KpiDefinition { CompanyId = amzn.Id, KpiKey = "aws_growth_margin", Label = "AWS Growth & Operating Margin", Unit = "%", DisplayOrder = 1, IsSuggested = true },
            new KpiDefinition { CompanyId = amzn.Id, KpiKey = "trainium_graviton", Label = "Trainium / Graviton Adoption", Unit = "Note", DisplayOrder = 2, IsSuggested = true },
            new KpiDefinition { CompanyId = amzn.Id, KpiKey = "ad_revenue_yoy", Label = "Advertising Revenue YoY", Unit = "%", DisplayOrder = 3, IsSuggested = true },

            new KpiDefinition { CompanyId = hood.Id, KpiKey = "net_deposits", Label = "Net Deposits (ex-Market Appreciation)", Unit = "$B", DisplayOrder = 1, IsSuggested = true },
            new KpiDefinition { CompanyId = hood.Id, KpiKey = "gold_subscribers", Label = "Robinhood Gold Subscribers", Unit = "M", DisplayOrder = 2, IsSuggested = true },

            new KpiDefinition { CompanyId = ge.Id, KpiKey = "leap_deliveries", Label = "LEAP New Engine Deliveries", Unit = "Units", DisplayOrder = 1, IsSuggested = true },
            new KpiDefinition { CompanyId = ge.Id, KpiKey = "cfm56_aftermarket", Label = "CFM56 Aftermarket Services YoY", Unit = "%", DisplayOrder = 2, IsSuggested = true }
        );

        // MSFT Price, Estimates (Consensus + Grade M), Thesis, Open Questions, Earnings Log
        db.PriceSnapshots.Add(new PriceSnapshot
        {
            CompanyId = msft.Id,
            Price = 531.33m,
            PriceAt = DateTimeOffset.UtcNow,
            Provider = "SeedMarketSnapshot",
            IsManual = false
        });

        db.EpsEstimates.AddRange(
            new EpsEstimate
            {
                CompanyId = msft.Id,
                FiscalYear = 2027,
                FiscalPeriodEnd = new DateOnly(2027, 6, 30),
                Basis = EpsBasis.Adjusted,
                EpsValue = 19.85m,
                Growth3Y5YCagr = 15.4m,
                AnalystCount = 48,
                SourceType = EstimateSourceType.Consensus,
                Grade = EvidenceGrade.B
            },
            new EpsEstimate
            {
                CompanyId = msft.Id,
                FiscalYear = 2028,
                FiscalPeriodEnd = new DateOnly(2028, 6, 30),
                Basis = EpsBasis.Adjusted,
                EpsValue = 23.10m,
                Growth3Y5YCagr = 15.4m,
                AnalystCount = 46,
                SourceType = EstimateSourceType.Consensus,
                Grade = EvidenceGrade.B
            },
            new EpsEstimate
            {
                CompanyId = msft.Id,
                FiscalYear = 2027,
                FiscalPeriodEnd = new DateOnly(2027, 6, 30),
                Basis = EpsBasis.Adjusted,
                EpsValue = 19.20m,
                Growth3Y5YCagr = 14.0m,
                SourceType = EstimateSourceType.OwnScenario,
                Grade = EvidenceGrade.M,
                IsOverride = true,
                OwnTargetPe = 30.0m
            }
        );

        db.ThesisVersions.Add(new ThesisVersion
        {
            CompanyId = msft.Id,
            VersionNo = 1,
            Status = ThesisStatus.Intact,
            WhyWatchOrOwn = "Enterprise cloud & AI workload compounder; Azure AI capacity monetization + M365 Copilot ARPU expansion. 核心逻辑：云与AI企业级工作负载持续变现。",
            TargetBuyValuation = "30.0x NTM P/E or < 1.9x Forward PEG",
            TargetPeReference = 30.0m,
            TargetBuyPrice = 576.00m,
            BullMilestonesJson = "[\"Azure CC growth >= 32% YoY\",\"Commercial RPO conversion accelerates\",\"CapEx intensity stabilizes as GPU utilization rises\"]",
            SellRedFlagsJson = "[\"Azure growth decelerates below 25% CC without capacity constraint\",\"Finance lease commitments outpace recognized cloud gross profit\"]"
        });

        db.OpenQuestions.AddRange(
            new OpenQuestion
            {
                CompanyId = msft.Id,
                QuestionText = "待验证问题：Azure AI supply constraint easing vs OpenAI inference revenue share durability in FY27?",
                Status = QuestionStatus.Open,
                Grade = EvidenceGrade.C
            },
            new OpenQuestion
            {
                CompanyId = msft.Id,
                QuestionText = "What % of Commercial RPO converts within 12 months vs multi-year commitments?",
                Status = QuestionStatus.Open,
                Grade = EvidenceGrade.AMinus
            }
        );

        db.EarningsLog.Add(new EarningsLogEntry
        {
            CompanyId = msft.Id,
            PeriodLabel = "FY26 Q1",
            ActualYoYQoQ = "Rev $65.6B (+16% YoY), Azure +33% CC",
            ConsensusOrPriorGuidance = "Azure +31-32% CC",
            NewGuidance = "Next Q Azure +31-32% CC; CapEx sequential step-up",
            AssumptionChanged = "Raised FY27 finance-lease CapEx run-rate; Azure AI demand still supply-bound",
            SourceUrl = "https://www.sec.gov/edgar/browse/?CIK=0000789019",
            SourceDate = new DateOnly(2026, 10, 27),
            Grade = EvidenceGrade.AMinus
        });

        // NVDA & AMZN basic price snapshots for watchlist richness
        db.PriceSnapshots.AddRange(
            new PriceSnapshot { CompanyId = nvda.Id, Price = 142.50m, Provider = "SeedMarketSnapshot", IsManual = false },
            new PriceSnapshot { CompanyId = amzn.Id, Price = 212.80m, Provider = "SeedMarketSnapshot", IsManual = false },
            new PriceSnapshot { CompanyId = hood.Id, Price = 38.40m, Provider = "SeedMarketSnapshot", IsManual = false }
        );

        // Seed 5Y daily 1BF-style historical forward P/E curve for MSFT (matching Bloomberg 1BF chart)
        var start = new DateOnly(2021, 10, 27);
        var end = new DateOnly(2026, 10, 27);
        var cur = start;
        var idx = 0;
        var pePoints = new List<HistoricalForwardPePoint>();
        var priceBars = new List<DailyPriceBar>();

        while (cur <= end)
        {
            if (cur.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                // Smooth cyclical 1BF curve between ~19x and ~35x ending at 25.337x
                var t = idx / 1250.0;
                var wave = 27.5 + 5.5 * Math.Sin(t * 14.0) + 2.2 * Math.Cos(t * 31.0);
                var pe = cur == end ? 25.337m : Math.Round((decimal)Math.Clamp(wave, 18.2, 35.4), 6);
                var ntmEps = Math.Round(10.0m + (decimal)t * 10.97m, 6);
                var close = Math.Round(pe * ntmEps, 6);

                priceBars.Add(new DailyPriceBar
                {
                    CompanyId = msft.Id,
                    TradeDate = cur,
                    ClosePrice = close,
                    Currency = "USD",
                    Provider = "SeedHistory"
                });

                pePoints.Add(new HistoricalForwardPePoint
                {
                    CompanyId = msft.Id,
                    AsOfDate = cur,
                    ClosePrice = close,
                    NtmEps = ntmEps,
                    Fy1Weight = 0.67m,
                    Fy2Weight = 0.33m,
                    ForwardPe = pe,
                    SeriesKind = HistoricalPeSeriesKind.PointInTime1BF,
                    Grade = EvidenceGrade.AMinus,
                    MethodologyNote = "Seeded daily 1BF blended forward 12M consensus P/E (Local CCY).",
                    SourceProvider = "Seed1BF"
                });

                idx++;
            }
            cur = cur.AddDays(1);
        }

        db.DailyPriceBars.AddRange(priceBars);
        db.HistoricalForwardPeSeries.AddRange(pePoints);

        await db.SaveChangesAsync(ct);
    }
}
