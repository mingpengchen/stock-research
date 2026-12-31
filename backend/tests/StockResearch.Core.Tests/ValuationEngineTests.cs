using StockResearch.Core.Domain;
using StockResearch.Core.Valuation;

namespace StockResearch.Core.Tests;

public class ValuationEngineTests
{
    [Fact]
    public void Compute_TimeWeightedNtmPe_And_DefaultNextYearPeg_AreExact()
    {
        // Intent: Verify NTM time-weighted P/E, FY+1 P/E, and default Next-Year Forward PEG with JSON formula trace (STR-2 Sec 3.2, STR-3 Sec 4).
        var input = new ValuationInput(
            Price: 400m,
            PriceAt: new DateTimeOffset(2026, 7, 1, 16, 0, 0, TimeSpan.Zero),
            AsOfDate: new DateOnly(2026, 7, 1),
            Fy1PeriodEnd: new DateOnly(2026, 12, 31),
            Fy1Eps: 10m,
            Fy1Basis: EpsBasis.Adjusted,
            Fy2PeriodEnd: new DateOnly(2027, 12, 31),
            Fy2Eps: 12m,
            Fy2Basis: EpsBasis.Adjusted,
            ConsensusNextYearGrowthPct: null, // derived: (12-10)/10*100 = 20%
            Consensus3To5YrCagrPct: 15m,
            AnalystCount: 42,
            SelectedGrowthBasis: GrowthBasis.NextYearConsensus,
            OwnEps: null,
            OwnGrowthPct: null,
            OwnTargetPe: null,
            OwnTargetPeg: null,
            OwnBasis: null);

        var result = ValuationEngine.Compute(input);

        Assert.NotNull(result.Fy1Weight);
        Assert.NotNull(result.Fy2Weight);
        Assert.Equal(1m, result.Fy1Weight!.Value + result.Fy2Weight!.Value);
        Assert.InRange(result.Fy1Weight.Value, 0.49m, 0.51m);
        Assert.InRange(result.TimeWeightedNtmEps!.Value, 10.95m, 11.05m);
        Assert.Equal(40m, result.Fy1Pe);
        Assert.InRange(result.NtmPe!.Value, 36.2m, 36.6m);
        Assert.Equal(GrowthBasis.NextYearConsensus, result.ActiveGrowthBasis);
        Assert.Equal(20m, result.ActiveGrowthPct);
        Assert.InRange(result.ForwardPeg!.Value, 1.81m, 1.83m);
        Assert.Null(result.MixedBasisWarning);
        Assert.Contains("400.00", result.FormulaTraceJson);
    }

    [Fact]
    public void Compute_GrowthBasisSwitching_SwitchesTo3To5YrCagr_And_OwnAssumption()
    {
        // Intent: Verify 1-click Forward PEG growth basis switching between Next-Year, 3-5Y CAGR, and Own Assumption (STR-2 Sec 3.2).
        var baseInput = new ValuationInput(
            Price: 300m,
            PriceAt: DateTimeOffset.UtcNow,
            AsOfDate: new DateOnly(2026, 1, 1),
            Fy1PeriodEnd: new DateOnly(2026, 12, 31),
            Fy1Eps: 10m,
            Fy1Basis: EpsBasis.Gaap,
            Fy2PeriodEnd: new DateOnly(2027, 12, 31),
            Fy2Eps: 12m,
            Fy2Basis: EpsBasis.Gaap,
            ConsensusNextYearGrowthPct: 20m,
            Consensus3To5YrCagrPct: 15m,
            AnalystCount: 30,
            SelectedGrowthBasis: GrowthBasis.ThreeToFiveYearCagr,
            OwnEps: 11m,
            OwnGrowthPct: 25m,
            OwnTargetPe: 28m,
            OwnTargetPeg: null,
            OwnBasis: EpsBasis.Gaap);

        var cagrResult = ValuationEngine.Compute(baseInput);
        Assert.Equal(15m, cagrResult.ActiveGrowthPct);
        Assert.Equal(2.0m, Math.Round(cagrResult.ForwardPeg!.Value, 2));

        var ownResult = ValuationEngine.Compute(baseInput with { SelectedGrowthBasis = GrowthBasis.OwnAssumption });
        Assert.Equal(25m, ownResult.ActiveGrowthPct);
        Assert.Equal(1.2m, Math.Round(ownResult.ForwardPeg!.Value, 2));
    }

    [Fact]
    public void Compute_MixedBasis_EmitsExplicitWarning()
    {
        // Intent: Verify mixed-basis warning when GAAP and Adjusted inputs are combined (STR-2 Sec 3.2, STR-3 Sec 4).
        var input = new ValuationInput(
            Price: 200m,
            PriceAt: DateTimeOffset.UtcNow,
            AsOfDate: new DateOnly(2026, 4, 1),
            Fy1PeriodEnd: new DateOnly(2026, 12, 31),
            Fy1Eps: 10m,
            Fy1Basis: EpsBasis.Gaap,
            Fy2PeriodEnd: new DateOnly(2027, 12, 31),
            Fy2Eps: 12m,
            Fy2Basis: EpsBasis.Adjusted,
            ConsensusNextYearGrowthPct: 20m,
            Consensus3To5YrCagrPct: null,
            AnalystCount: 15,
            SelectedGrowthBasis: GrowthBasis.NextYearConsensus,
            OwnEps: null,
            OwnGrowthPct: null,
            OwnTargetPe: null,
            OwnTargetPeg: null,
            OwnBasis: null);

        var result = ValuationEngine.Compute(input);

        Assert.NotNull(result.MixedBasisWarning);
        Assert.Contains("Gaap", result.MixedBasisWarning);
        Assert.Contains("Adjusted", result.MixedBasisWarning);
    }

    [Fact]
    public void Compute_MissingOrNonPositiveInputs_ReturnNull_NeverZero()
    {
        // Intent: Verify SQL NULL = N/D discipline: missing or non-positive values remain null and are never coerced to 0 (STR-2 Sec 1, STR-3 Sec 3).
        var missingPrice = new ValuationInput(
            Price: null,
            PriceAt: null,
            AsOfDate: new DateOnly(2026, 4, 1),
            Fy1PeriodEnd: new DateOnly(2026, 12, 31),
            Fy1Eps: 10m,
            Fy1Basis: EpsBasis.Gaap,
            Fy2PeriodEnd: new DateOnly(2027, 12, 31),
            Fy2Eps: 12m,
            Fy2Basis: EpsBasis.Gaap,
            ConsensusNextYearGrowthPct: 20m,
            Consensus3To5YrCagrPct: null,
            AnalystCount: 10,
            SelectedGrowthBasis: GrowthBasis.NextYearConsensus,
            OwnEps: null,
            OwnGrowthPct: null,
            OwnTargetPe: null,
            OwnTargetPeg: null,
            OwnBasis: null);

        var result = ValuationEngine.Compute(missingPrice);
        Assert.Null(result.NtmPe);
        Assert.Null(result.Fy1Pe);
        Assert.Null(result.ForwardPeg);
        Assert.Equal("N/D", NdFormat.Format(result.NtmPe));

        var negativeEps = missingPrice with { Price = 100m, Fy1Eps = -2m, Fy2Eps = -1m };
        var negResult = ValuationEngine.Compute(negativeEps);
        Assert.Null(negResult.NtmPe);
        Assert.Null(negResult.Fy1Pe);
        Assert.Null(negResult.ForwardPeg);
    }

    [Fact]
    public void Compute_GradeMOwnScenario_IsolatedAndComputesImpliedBuyPrice()
    {
        // Intent: Verify Grade M own-scenario buy target is isolated from consensus and computes implied max buy price (STR-2 Sec 3.2).
        var input = new ValuationInput(
            Price: 531.33m,
            PriceAt: DateTimeOffset.UtcNow,
            AsOfDate: new DateOnly(2026, 10, 27),
            Fy1PeriodEnd: new DateOnly(2027, 6, 30),
            Fy1Eps: 20m,
            Fy1Basis: EpsBasis.Adjusted,
            Fy2PeriodEnd: new DateOnly(2028, 6, 30),
            Fy2Eps: 23m,
            Fy2Basis: EpsBasis.Adjusted,
            ConsensusNextYearGrowthPct: 15m,
            Consensus3To5YrCagrPct: 16m,
            AnalystCount: 45,
            SelectedGrowthBasis: GrowthBasis.NextYearConsensus,
            OwnEps: 19m,
            OwnGrowthPct: 14m,
            OwnTargetPe: 30m,
            OwnTargetPeg: null,
            OwnBasis: EpsBasis.Adjusted);

        var result = ValuationEngine.Compute(input);

        Assert.Equal(EvidenceGrade.M, result.OwnScenarioGrade);
        Assert.Equal(570m, result.OwnImpliedTargetBuyPrice);
        // Consensus NTM P/E must remain unaffected by OwnEps=19
        Assert.NotEqual(531.33m / 19m, result.NtmPe);
    }

    [Fact]
    public void ComputeHistoricalStats_ComputesMeanStdDevAndPercentile()
    {
        // Intent: Verify 5Y historical forward P/E statistics (mean, ±1 SD, min, max, percentile) for Bloomberg 1BF chart (STR-3 Sec 4).
        var series = new decimal[] { 20m, 22m, 24m, 26m, 28m, 30m, 32m, 34m };
        var stats = ValuationEngine.ComputeHistoricalStats(series, currentPe: 26m);

        Assert.Equal(27m, stats.Mean);
        Assert.Equal(20m, stats.Min);
        Assert.Equal(34m, stats.Max);
        Assert.NotNull(stats.StdDev);
        Assert.True(stats.PlusOneSd > stats.Mean);
        Assert.True(stats.MinusOneSd < stats.Mean);
        Assert.Equal(50m, stats.CurrentPercentile);
        Assert.Equal(8, stats.SampleCount);
    }

    [Fact]
    public void HistoricalPeCalculator_LabelsSeriesKindAndGradeHonestly()
    {
        // Intent: Verify 1BF PointInTime vs Grade C free proxy labeling so proxies are never disguised as PIT consensus (STR-3 Sec 4).
        var pit = HistoricalPeCalculator.ComputePointInTime1BF(
            new DateOnly(2026, 10, 27),
            531.33m,
            new DateOnly(2027, 6, 30),
            20m,
            23m,
            HistoricalPeSeriesKind.PointInTime1BF,
            EvidenceGrade.AMinus,
            "DailyAutoCapture");

        Assert.NotNull(pit);
        Assert.Equal(HistoricalPeSeriesKind.PointInTime1BF, pit!.SeriesKind);
        Assert.Equal(EvidenceGrade.AMinus, pit.Grade);
        Assert.Contains("1BF", pit.MethodologyNote);

        var proxy = HistoricalPeCalculator.ComputePointInTime1BF(
            new DateOnly(2024, 1, 15),
            380m,
            new DateOnly(2024, 6, 30),
            11m,
            12.5m,
            HistoricalPeSeriesKind.RealizedForwardProxy,
            EvidenceGrade.C,
            "SecEdgarXbrl");

        Assert.NotNull(proxy);
        Assert.Equal(HistoricalPeSeriesKind.RealizedForwardProxy, proxy!.SeriesKind);
        Assert.Equal(EvidenceGrade.C, proxy.Grade);
        Assert.Contains("Grade C", proxy.MethodologyNote);
    }
}
