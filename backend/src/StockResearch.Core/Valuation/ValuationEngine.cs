using System.Text.Json;
using StockResearch.Core.Domain;

namespace StockResearch.Core.Valuation;

public sealed record ValuationInput(
    decimal? Price,
    DateTimeOffset? PriceAt,
    DateOnly AsOfDate,
    DateOnly? Fy1PeriodEnd,
    decimal? Fy1Eps,
    EpsBasis? Fy1Basis,
    DateOnly? Fy2PeriodEnd,
    decimal? Fy2Eps,
    EpsBasis? Fy2Basis,
    decimal? ConsensusNextYearGrowthPct,
    decimal? Consensus3To5YrCagrPct,
    int? AnalystCount,
    GrowthBasis SelectedGrowthBasis,
    decimal? OwnEps,
    decimal? OwnGrowthPct,
    decimal? OwnTargetPe,
    decimal? OwnTargetPeg,
    EpsBasis? OwnBasis,
    IReadOnlyList<decimal>? HistoricalPeValues = null);

public sealed record HistoricalPeStats(
    decimal? Mean,
    decimal? StdDev,
    decimal? PlusOneSd,
    decimal? MinusOneSd,
    decimal? Min,
    decimal? Max,
    decimal? CurrentPercentile,
    int SampleCount);

public sealed record ValuationFormulaTrace(
    decimal? Price,
    DateTimeOffset? PriceAt,
    DateOnly AsOfDate,
    DateOnly? Fy1PeriodEnd,
    decimal? Fy1Weight,
    decimal? Fy2Weight,
    decimal? Fy1Eps,
    EpsBasis? Fy1Basis,
    decimal? Fy2Eps,
    EpsBasis? Fy2Basis,
    decimal? TimeWeightedNtmEps,
    string NtmEpsFormula,
    decimal? NtmPe,
    string NtmPeFormula,
    decimal? Fy1Pe,
    string Fy1PeFormula,
    GrowthBasis ActiveGrowthBasis,
    decimal? ActiveGrowthPct,
    decimal? ForwardPeg,
    string ForwardPegFormula,
    string? MixedBasisWarning,
    decimal? OwnEps,
    decimal? OwnGrowthPct,
    decimal? OwnTargetPe,
    decimal? OwnTargetPeg,
    decimal? OwnImpliedTargetBuyPrice,
    string? OwnTargetFormula);

public sealed record ValuationResult(
    decimal? Price,
    decimal? Fy1Weight,
    decimal? Fy2Weight,
    decimal? TimeWeightedNtmEps,
    decimal? NtmPe,
    decimal? Fy1Pe,
    GrowthBasis ActiveGrowthBasis,
    decimal? ActiveGrowthPct,
    decimal? ForwardPeg,
    string? MixedBasisWarning,
    decimal? OwnImpliedTargetBuyPrice,
    EvidenceGrade OwnScenarioGrade,
    HistoricalPeStats HistoricalStats,
    ValuationFormulaTrace FormulaTrace,
    string FormulaTraceJson);

public static class ValuationEngine
{
    private static readonly JsonSerializerOptions TraceJsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static (decimal Fy1Weight, decimal Fy2Weight) ComputeTimeWeights(DateOnly asOfDate, DateOnly fy1PeriodEnd)
    {
        var remainingDays = fy1PeriodEnd.DayNumber - asOfDate.DayNumber;
        if (remainingDays <= 0)
        {
            return (0m, 1m);
        }

        if (remainingDays >= 365)
        {
            return (1m, 0m);
        }

        var fy1Weight = Math.Round(remainingDays / 365.25m, 6, MidpointRounding.AwayFromZero);
        var fy2Weight = Math.Round(1m - fy1Weight, 6, MidpointRounding.AwayFromZero);
        return (fy1Weight, fy2Weight);
    }

    public static ValuationResult Compute(ValuationInput input)
    {
        decimal? fy1Weight = null;
        decimal? fy2Weight = null;
        decimal? ntmEps = null;
        string ntmEpsFormula = "N/D (missing FY1/FY2 consensus EPS or FY1 period end)";

        if (input.Fy1PeriodEnd.HasValue && input.Fy1Eps.HasValue && input.Fy2Eps.HasValue)
        {
            var weights = ComputeTimeWeights(input.AsOfDate, input.Fy1PeriodEnd.Value);
            fy1Weight = weights.Fy1Weight;
            fy2Weight = weights.Fy2Weight;
            ntmEps = Math.Round(
                fy1Weight.Value * input.Fy1Eps.Value + fy2Weight.Value * input.Fy2Eps.Value,
                6,
                MidpointRounding.AwayFromZero);
            ntmEpsFormula = $"({fy1Weight.Value:F4} × {input.Fy1Eps.Value:F4}) + ({fy2Weight.Value:F4} × {input.Fy2Eps.Value:F4}) = {ntmEps.Value:F4}";
        }
        else if (input.Fy1Eps.HasValue && !input.Fy2Eps.HasValue && input.Fy1PeriodEnd.HasValue)
        {
            var weights = ComputeTimeWeights(input.AsOfDate, input.Fy1PeriodEnd.Value);
            fy1Weight = weights.Fy1Weight;
            fy2Weight = weights.Fy2Weight;
            if (fy1Weight.Value == 1m)
            {
                ntmEps = input.Fy1Eps.Value;
                ntmEpsFormula = $"1.0000 × {input.Fy1Eps.Value:F4} = {ntmEps.Value:F4}";
            }
        }

        decimal? ntmPe = null;
        string ntmPeFormula = "N/D";
        if (input.Price is > 0 && ntmEps is > 0)
        {
            ntmPe = Math.Round(input.Price.Value / ntmEps.Value, 6, MidpointRounding.AwayFromZero);
            ntmPeFormula = $"{input.Price.Value:F2} ÷ {ntmEps.Value:F4} = {ntmPe.Value:F2}x";
        }
        else if (input.Price is > 0 && ntmEps is <= 0)
        {
            ntmPeFormula = "N/D (non-positive NTM EPS)";
        }

        decimal? fy1Pe = null;
        string fy1PeFormula = "N/D";
        if (input.Price is > 0 && input.Fy1Eps is > 0)
        {
            fy1Pe = Math.Round(input.Price.Value / input.Fy1Eps.Value, 6, MidpointRounding.AwayFromZero);
            fy1PeFormula = $"{input.Price.Value:F2} ÷ {input.Fy1Eps.Value:F4} = {fy1Pe.Value:F2}x";
        }
        else if (input.Price is > 0 && input.Fy1Eps is <= 0)
        {
            fy1PeFormula = "N/D (non-positive FY+1 EPS)";
        }

        // Growth basis resolution
        decimal? nextYearGrowth = input.ConsensusNextYearGrowthPct;
        if (!nextYearGrowth.HasValue && input.Fy1Eps is > 0 && input.Fy2Eps.HasValue)
        {
            nextYearGrowth = Math.Round(
                ((input.Fy2Eps.Value - input.Fy1Eps.Value) / Math.Abs(input.Fy1Eps.Value)) * 100m,
                6,
                MidpointRounding.AwayFromZero);
        }

        decimal? activeGrowthPct = input.SelectedGrowthBasis switch
        {
            GrowthBasis.NextYearConsensus => nextYearGrowth,
            GrowthBasis.ThreeToFiveYearCagr => input.Consensus3To5YrCagrPct,
            GrowthBasis.OwnAssumption => input.OwnGrowthPct,
            _ => null
        };

        decimal? forwardPeg = null;
        string forwardPegFormula = "N/D";
        if (ntmPe.HasValue && activeGrowthPct is > 0)
        {
            forwardPeg = Math.Round(ntmPe.Value / activeGrowthPct.Value, 6, MidpointRounding.AwayFromZero);
            forwardPegFormula = $"{ntmPe.Value:F2}x ÷ {activeGrowthPct.Value:F2}% = {forwardPeg.Value:F2}";
        }
        else if (ntmPe.HasValue && activeGrowthPct is <= 0)
        {
            forwardPegFormula = "N/D (non-positive growth rate)";
        }

        // Mixed-basis warning detection
        var warnings = new List<string>();
        if (input.Fy1Basis.HasValue && input.Fy2Basis.HasValue && input.Fy1Basis != input.Fy2Basis)
        {
            warnings.Add($"FY1 ({input.Fy1Basis}) and FY2 ({input.Fy2Basis}) EPS bases differ.");
        }

        if (input.SelectedGrowthBasis == GrowthBasis.OwnAssumption &&
            input.OwnBasis.HasValue &&
            input.Fy1Basis.HasValue &&
            input.OwnBasis != input.Fy1Basis)
        {
            warnings.Add($"Consensus P/E ({input.Fy1Basis}) mixed with Own Assumption growth ({input.OwnBasis}).");
        }

        string? mixedBasisWarning = warnings.Count > 0 ? string.Join(" ", warnings) : null;

        // Grade M own-scenario implied target buy price (isolated from consensus)
        decimal? ownEffectiveEps = input.OwnEps ?? ntmEps;
        decimal? ownImpliedTargetBuyPrice = null;
        string? ownTargetFormula = null;

        if (ownEffectiveEps is > 0)
        {
            if (input.OwnTargetPe is > 0)
            {
                ownImpliedTargetBuyPrice = Math.Round(
                    input.OwnTargetPe.Value * ownEffectiveEps.Value,
                    6,
                    MidpointRounding.AwayFromZero);
                ownTargetFormula = $"{input.OwnTargetPe.Value:F2}x × ${ownEffectiveEps.Value:F2} = ${ownImpliedTargetBuyPrice.Value:F2} (Grade M)";
            }
            else if (input.OwnTargetPeg is > 0 && input.OwnGrowthPct is > 0)
            {
                var impliedPe = input.OwnTargetPeg.Value * input.OwnGrowthPct.Value;
                ownImpliedTargetBuyPrice = Math.Round(
                    impliedPe * ownEffectiveEps.Value,
                    6,
                    MidpointRounding.AwayFromZero);
                ownTargetFormula = $"({input.OwnTargetPeg.Value:F2} PEG × {input.OwnGrowthPct.Value:F2}%) × ${ownEffectiveEps.Value:F2} = ${ownImpliedTargetBuyPrice.Value:F2} (Grade M)";
            }
        }

        var historicalStats = ComputeHistoricalStats(input.HistoricalPeValues, ntmPe);

        var trace = new ValuationFormulaTrace(
            input.Price,
            input.PriceAt,
            input.AsOfDate,
            input.Fy1PeriodEnd,
            fy1Weight,
            fy2Weight,
            input.Fy1Eps,
            input.Fy1Basis,
            input.Fy2Eps,
            input.Fy2Basis,
            ntmEps,
            ntmEpsFormula,
            ntmPe,
            ntmPeFormula,
            fy1Pe,
            fy1PeFormula,
            input.SelectedGrowthBasis,
            activeGrowthPct,
            forwardPeg,
            forwardPegFormula,
            mixedBasisWarning,
            input.OwnEps,
            input.OwnGrowthPct,
            input.OwnTargetPe,
            input.OwnTargetPeg,
            ownImpliedTargetBuyPrice,
            ownTargetFormula);

        var traceJson = JsonSerializer.Serialize(trace, TraceJsonOptions);

        return new ValuationResult(
            input.Price,
            fy1Weight,
            fy2Weight,
            ntmEps,
            ntmPe,
            fy1Pe,
            input.SelectedGrowthBasis,
            activeGrowthPct,
            forwardPeg,
            mixedBasisWarning,
            ownImpliedTargetBuyPrice,
            EvidenceGrade.M,
            historicalStats,
            trace,
            traceJson);
    }

    public static HistoricalPeStats ComputeHistoricalStats(IReadOnlyList<decimal>? values, decimal? currentPe)
    {
        if (values is null || values.Count == 0)
        {
            return new HistoricalPeStats(null, null, null, null, null, null, null, 0);
        }

        var valid = values.Where(v => v > 0).ToList();
        if (valid.Count == 0)
        {
            return new HistoricalPeStats(null, null, null, null, null, null, null, 0);
        }

        var count = valid.Count;
        var mean = valid.Average();
        var variance = valid.Sum(v => (double)((v - mean) * (v - mean))) / count;
        var stdDev = (decimal)Math.Sqrt(variance);
        var min = valid.Min();
        var max = valid.Max();

        decimal? percentile = null;
        if (currentPe.HasValue)
        {
            var lessOrEqual = valid.Count(v => v <= currentPe.Value);
            percentile = Math.Round((decimal)lessOrEqual / count * 100m, 2, MidpointRounding.AwayFromZero);
        }

        return new HistoricalPeStats(
            Math.Round(mean, 6, MidpointRounding.AwayFromZero),
            Math.Round(stdDev, 6, MidpointRounding.AwayFromZero),
            Math.Round(mean + stdDev, 6, MidpointRounding.AwayFromZero),
            Math.Round(mean - stdDev, 6, MidpointRounding.AwayFromZero),
            Math.Round(min, 6, MidpointRounding.AwayFromZero),
            Math.Round(max, 6, MidpointRounding.AwayFromZero),
            percentile,
            count);
    }
}
